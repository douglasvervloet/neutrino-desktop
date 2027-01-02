using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace DevJR;

/// <summary>
/// Roda um programa no AppContainer, o isolamento do próprio Windows: ele só grava na pasta dada, não lê os arquivos da pessoa, não usa a rede nem mexe em outros programas.
/// O .NET não sabe abrir um programa assim; quem abre é uma segunda cópia deste executável (<see cref="Abrir"/>).
/// </summary>
[SupportedOSPlatform("windows")]
public static class AreaIsolada
{
    private const string Opcao = "--na-area-isolada";
    private const uint SemJanelaPreta = 0x08000000, AmbienteUnicode = 0x400, ComAtributos = 0x80000, SempreEsperar = uint.MaxValue, TodosOsAcessos = 0x10000000;
    private const int UsarSaidas = 0x100, MaximoDeProgramas = 20;
    /// <summary>O código devolvido quando o isolamento falhou e o programa nem começou.</summary>
    public const int NaoAbriu = 0x4E4F;
    private const nint DoIsolamento = 0x20009, DasSaidas = 0x20002, DoGrupo = 0x2000D;
    private const long MaiorMemoria = 1L << 30;

    // O script não recebe as outras variáveis do ambiente, onde pode haver chaves e senhas
    private static readonly string[] DoSistema = ["SystemRoot", "windir", "SystemDrive", "ComSpec", "PATHEXT", "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432", "CommonProgramFiles", "ProgramData", "PUBLIC", "OS", "NUMBER_OF_PROCESSORS", "PROCESSOR_ARCHITECTURE"];
    private static readonly string[] DaCasa = ["USERPROFILE", "HOME", "APPDATA", "LOCALAPPDATA", "TEMP", "TMP"];

    /// <summary>Faz o programa abrir isolado, gravando só na pasta dele e numa casa vazia ao lado. As permissões somem com as pastas; o devolvido apaga o registro do isolamento.</summary>
    public static IDisposable Levar(ProcessStartInfo inicio)
    {
        string nome = $"DevJR-{Guid.NewGuid():N}", lugar = inicio.WorkingDirectory;
        if (CreateAppContainerProfile(nome, nome, nome, 0, 0, out nint sid) is not 0 and var erro)
            throw new Win32Exception(erro);
        try
        {
            foreach (string caminho in new[] { lugar, Casa(lugar) })
            {
                var pasta = Directory.CreateDirectory(caminho);
                var permissoes = pasta.GetAccessControl();
                permissoes.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid), FileSystemRights.Modify, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                pasta.SetAccessControl(permissoes);
            }
        }
        catch
        {
            DeleteAppContainerProfile(nome);
            throw;
        }
        finally
        {
            FreeSid(sid);
        }
        string[] argumentos = [Opcao, lugar, nome, inicio.FileName, .. inicio.ArgumentList];
        inicio.ArgumentList.Clear();
        foreach (string a in argumentos)
            inicio.ArgumentList.Add(a);
        inicio.FileName = Environment.ProcessPath!;
        // A segunda cópia ainda não está isolada: não pode começar na pasta do script, de onde o Windows carregaria bibliotecas
        inicio.WorkingDirectory = AppContext.BaseDirectory;
        return new Registro(nome);
    }

    private sealed class Registro(string nome) : IDisposable
    {
        public void Dispose() => DeleteAppContainerProfile(nome);
    }

    private static string Casa(string pasta) => pasta + "-casa";

    /// <summary>A segunda cópia: abre o programa isolado, espera e devolve o código dele. Null quando não foi chamada para isso.</summary>
    public static int? Abrir(string[] argumentos)
    {
        if (argumentos is not [Opcao, var lugar, var nome, var programa, ..])
            return null;
        // O resto da linha vai como veio, já com as aspas certas
        string tudo = Environment.CommandLine, linha = tudo[(tudo.IndexOf(nome, StringComparison.Ordinal) + nome.Length)..].TrimStart();
        nint sid = Sid(nome), grupo = Grupo(), lista = 0, isolamento = Marshal.AllocHGlobal(24), saidas = Marshal.AllocHGlobal(24), grupos = Marshal.AllocHGlobal(8);
        try
        {
            // SECURITY_CAPABILITIES sem nenhuma permissão a mais: nem rede
            Marshal.WriteIntPtr(isolamento, 0, sid);
            Marshal.WriteIntPtr(isolamento, 8, 0);
            Marshal.WriteInt64(isolamento, 16, 0);
            nint[] trio = [GetStdHandle(-10), GetStdHandle(-11), GetStdHandle(-12)];
            for (int i = 0; i < trio.Length; i++)
            {
                SetHandleInformation(trio[i], 1, 1);      // o filho pode usar
                Marshal.WriteIntPtr(saidas, i * 8, trio[i]);
            }
            Marshal.WriteIntPtr(grupos, grupo);
            nint tamanho = 0;
            InitializeProcThreadAttributeList(0, 3, 0, ref tamanho);
            lista = Marshal.AllocHGlobal(tamanho);
            if (!InitializeProcThreadAttributeList(lista, 3, 0, ref tamanho)
                || !UpdateProcThreadAttribute(lista, 0, DoIsolamento, isolamento, 24, 0, 0)
                || !UpdateProcThreadAttribute(lista, 0, DasSaidas, saidas, 24, 0, 0)
                || !UpdateProcThreadAttribute(lista, 0, DoGrupo, grupos, 8, 0, 0))
                throw new Win32Exception();
            var inicio = new Inicio { Tamanho = Marshal.SizeOf<Inicio>(), Area = AreaSemTela(nome), Opcoes = UsarSaidas, Entrada = trio[0], Saida = trio[1], Erro = trio[2], Lista = lista };
            if (!CreateProcessW(programa, [.. linha, '\0'], 0, 0, true, SemJanelaPreta | AmbienteUnicode | ComAtributos, Ambiente(lugar), lugar, ref inicio, out var aberto))
                throw new Win32Exception();
            WaitForSingleObject(aberto.Processo, SempreEsperar);
            GetExitCodeProcess(aberto.Processo, out int codigo);
            TerminateJobObject(grupo, 0);      // o que o script deixou aberto
            return codigo;
        }
        catch (Win32Exception e)
        {
            Console.Error.WriteLine("Não abriu isolado: " + e.Message);
            return NaoAbriu;
        }
    }

    private static nint Sid(string nome) => DeriveAppContainerSidFromAppContainerName(nome, out nint sid) is var erro && erro == 0 ? sid : throw new Win32Exception(erro);

    // As janelas que o script abrir ficam numa área de trabalho que ninguém vê; ela some com esta cópia
    private static nint AreaSemTela(string perfil)
    {
        string nome = $"DevJR-{Guid.NewGuid():N}";
        using var pessoa = WindowsIdentity.GetCurrent();
        // O script (nível baixo, LW) só cria e usa janelas: não pode pôr esta área na frente da pessoa nem mudar as permissões dela
        string quem = $"D:(A;;GA;;;{pessoa.User})(A;;0x200C7;;;{new SecurityIdentifier(Sid(perfil))})S:(ML;;NW;;;LW)";
        if (!ConvertStringSecurityDescriptorToSecurityDescriptorW(quem, 1, out nint permissoes, 0))
            throw new Win32Exception();
        var seguranca = new Seguranca { Tamanho = Marshal.SizeOf<Seguranca>(), Permissoes = permissoes };
        if (CreateDesktopW(nome, 0, 0, 0, TodosOsAcessos, ref seguranca) == 0)
            throw new Win32Exception();
        return Marshal.StringToHGlobalUni(nome);
    }

    private static nint Ambiente(string lugar)
    {
        string casa = Casa(lugar), sistema = Environment.SystemDirectory, windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string setePasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerShell", "7");
        var tudo = DoSistema.Select(n => (Nome: n, Valor: Environment.GetEnvironmentVariable(n))).Where(v => v.Valor is not null)
            .Concat(DaCasa.Select(n => (Nome: n, Valor: (string?)casa)))
            .Append((Nome: "PATH", Valor: string.Join(';', sistema, windows, Path.Combine(sistema, "Wbem"), Path.Combine(sistema, "WindowsPowerShell", "v1.0"), setePasta)))
            .Append((Nome: "USERNAME", Valor: "pessoa")).Append((Nome: "COMPUTERNAME", Valor: "TESTE"))
            // Sem isto, o 5.1 grava o cache dele na pasta do script
            .Append((Nome: "PSModuleAnalysisCachePath", Valor: Path.Combine(casa, "cache")));
        return Marshal.StringToHGlobalUni(string.Concat(tudo.OrderBy(v => v.Nome, StringComparer.OrdinalIgnoreCase).Select(v => $"{v.Nome}={v.Valor}\0")) + "\0");
    }

    // Um script que abre programas sem parar ou enche a memória não trava o computador, e tudo fecha com esta cópia
    private static nint Grupo()
    {
        nint grupo = CreateJobObjectW(0, null);
        var limites = new Limites { Opcoes = 0x2000 | 0x8 | 0x200, Programas = MaximoDeProgramas, MemoriaDoGrupo = (nuint)MaiorMemoria };
        if (!SetInformationJobObject(grupo, 9, ref limites, Marshal.SizeOf<Limites>()))
            throw new Win32Exception();
        // Nem as janelas e a área de transferência da pessoa, nem a resolução, os ajustes, a troca de área ou desligar o computador
        int tela = 0xFF;
        if (!SetInformationJobObject(grupo, 4, ref tela, sizeof(int)))
            throw new Win32Exception();
        return grupo;
    }

    /// <summary>JOBOBJECT_EXTENDED_LIMIT_INFORMATION</summary>
    private struct Limites
    {
        public long TempoDoProcesso, TempoDoGrupo;
        public uint Opcoes;
        public nuint MenorUso, MaiorUso;
        public uint Programas;
        public nuint Afinidade;
        public uint Prioridade, Agendamento;
        public ulong Leituras, Gravacoes, Outras, BytesLidos, BytesGravados, BytesOutros;
        public nuint MemoriaDoProcesso, MemoriaDoGrupo, PicoDoProcesso, PicoDoGrupo;
    }

    // O STARTUPINFOEX e o PROCESS_INFORMATION do Windows
    private struct Inicio
    {
        public int Tamanho;
        public nint Reservado, Area, Titulo;
        public int X, Y, Largura, Altura, Colunas, Linhas, Cores, Opcoes;
        public short Mostrar, TamanhoDoReservado;
        public nint Reservado2, Entrada, Saida, Erro, Lista;
    }

    private struct Seguranca { public int Tamanho; public nint Permissoes; public int Herdar; }

    private struct Aberto { public nint Processo, Linha; public int Id, IdDaLinha; }

    [DllImport("userenv.dll", CharSet = CharSet.Unicode)] private static extern int DeriveAppContainerSidFromAppContainerName(string nome, out nint sid);
    [DllImport("userenv.dll", CharSet = CharSet.Unicode)] private static extern int CreateAppContainerProfile(string nome, string titulo, string descricao, nint permissoes, int quantas, out nint sid);
    [DllImport("userenv.dll", CharSet = CharSet.Unicode)] private static extern int DeleteAppContainerProfile(string nome);
    [DllImport("advapi32.dll")] private static extern nint FreeSid(nint sid);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string texto, int versao, out nint permissoes, nint tamanho);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern nint CreateDesktopW(string nome, nint tela, nint modo, uint opcoes, uint acesso, ref Seguranca seguranca);
    [DllImport("kernel32.dll")] private static extern nint GetStdHandle(int qual);
    [DllImport("kernel32.dll")] private static extern bool SetHandleInformation(nint saida, uint quais, uint valor);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern nint CreateJobObjectW(nint seguranca, string? nome);
    [DllImport("kernel32.dll")] private static extern bool TerminateJobObject(nint grupo, uint codigo);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetInformationJobObject(nint grupo, int classe, ref Limites dados, int tamanho);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetInformationJobObject(nint grupo, int classe, ref int dados, int tamanho);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool InitializeProcThreadAttributeList(nint lista, int quantos, int opcoes, ref nint tamanho);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool UpdateProcThreadAttribute(nint lista, uint opcoes, nint qual, nint valor, nint tamanho, nint antes, nint devolvido);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessW(string? programa, char[] linha, nint seguranca, nint segurancaDaLinha, bool herdar, uint opcoes, nint ambiente, string? pasta, ref Inicio inicio, out Aberto aberto);
    [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(nint processo, uint prazo);
    [DllImport("kernel32.dll")] private static extern bool GetExitCodeProcess(nint processo, out int codigo);
}
