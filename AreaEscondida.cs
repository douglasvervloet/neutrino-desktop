using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.RegularExpressions;

namespace DevJR;

/// <summary>
/// Uma área de trabalho do Windows que ninguém vê. Os programas testados abrem nela: não aparecem na tela nem na barra de tarefas e não tiram o foco da pessoa.
/// O .NET não sabe abrir um programa em outra área; quem abre é uma segunda cópia deste executável (<see cref="Abrir"/>), e os filhos herdam a área.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class AreaEscondida : IDisposable
{
    private const string Opcao = "--na-area-escondida";
    private const uint SemJanelaPreta = 0x08000000, SempreEsperar = uint.MaxValue;
    private const int UsarSaidas = 0x100;
    private readonly nint _area;
    /// <summary>O nome pelo qual outro programa abre nesta área.</summary>
    public string Nome { get; } = $"DevJR-{Guid.NewGuid():N}";

    public AreaEscondida()
    {
        _area = AreaIsolada.CriarArea(Nome, null);
    }

    /// <summary>Faz o programa abrir nesta área.</summary>
    public void Levar(ProcessStartInfo inicio)
    {
        string argumentos = inicio.ArgumentList.Count > 0 ? string.Join(' ', inicio.ArgumentList.Select(EntreAspas)) : inicio.Arguments;
        inicio.ArgumentList.Clear();
        inicio.Arguments = $"{Opcao} {Nome} \"{inicio.FileName}\" {argumentos}";
        inicio.FileName = Environment.ProcessPath!;
    }

    // Pela regra do Windows, a barra antes de uma aspa vale em dobro
    private static string EntreAspas(string argumento) => $"\"{Regex.Replace(argumento, @"(\\*)("")|(\\+)$", m => m.Groups[2].Success ? m.Groups[1].Value + m.Groups[1].Value + "\\\"" : m.Value + m.Value)}\"";

    /// <summary>Roda numa linha de execução presa a esta área: só assim ela enxerga as janelas daqui.</summary>
    public Task Dentro(Action fazer)
    {
        var fim = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        new Thread(() =>
        {
            try
            {
                if (!SetThreadDesktop(_area))
                    throw new Win32Exception();
                fazer();
                fim.SetResult();
            }
            catch (Exception e)
            {
                fim.SetException(e);
            }
        }) { IsBackground = true }.Start();
        return fim.Task;
    }

    /// <summary>A segunda cópia: abre o programa na área, espera e devolve o código dele. Null quando não foi chamada para isso.</summary>
    public static int? Abrir(string[] argumentos)
    {
        if (argumentos is not [Opcao, var nome, ..])
            return null;
        string tudo = Environment.CommandLine, linha = tudo[(tudo.IndexOf(nome, StringComparison.Ordinal) + nome.Length + 1)..];
        var inicio = new Inicio { Tamanho = Marshal.SizeOf<Inicio>(), Area = nome, Opcoes = UsarSaidas, Entrada = GetStdHandle(-10), Saida = GetStdHandle(-11), Erro = GetStdHandle(-12) };
        foreach (nint saida in new[] { inicio.Entrada, inicio.Saida, inicio.Erro })
            SetHandleInformation(saida, 1, 1);      // o filho pode usar
        if (!CreateProcessW(null, linha.ToCharArray().Append('\0').ToArray(), 0, 0, true, SemJanelaPreta, 0, null, ref inicio, out var aberto))
            return Marshal.GetLastWin32Error();
        WaitForSingleObject(aberto.Processo, SempreEsperar);
        GetExitCodeProcess(aberto.Processo, out int codigo);
        return codigo;
    }

    public void Dispose() => CloseDesktop(_area);

    // O STARTUPINFO e o PROCESS_INFORMATION do Windows
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Inicio
    {
        public int Tamanho;
        public string? Reservado, Area, Titulo;
        public int X, Y, Largura, Altura, Colunas, Linhas, Cores, Opcoes;
        public short Mostrar, TamanhoDoReservado;
        public nint Reservado2, Entrada, Saida, Erro;
    }

    private struct Aberto { public nint Processo, Linha; public int Id, IdDaLinha; }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetThreadDesktop(nint area);
    [DllImport("user32.dll")] private static extern bool CloseDesktop(nint area);
    [DllImport("kernel32.dll")] private static extern nint GetStdHandle(int qual);
    [DllImport("kernel32.dll")] private static extern bool SetHandleInformation(nint saida, uint quais, uint valor);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessW(string? programa, char[] linha, nint seguranca, nint segurancaDaLinha, bool herdar, uint opcoes, nint ambiente, string? pasta, ref Inicio inicio, out Aberto aberto);
    [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(nint processo, uint prazo);
    [DllImport("kernel32.dll")] private static extern bool GetExitCodeProcess(nint processo, out int codigo);
}
