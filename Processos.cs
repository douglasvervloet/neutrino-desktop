using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NeutrinoDesktop;

/// <summary>Os programas que o aplicativo abre (o motor, a conferência, os testes, o navegador): se ele cair, o Windows fecha todos.</summary>
public static class Processos
{
    private static readonly Lock Vez = new();
    private static nint _grupo;

    public static void FecharJunto(Process processo)
    {
        if (!OperatingSystem.IsWindows())
            return;
        lock (Vez)
        {
            if (_grupo == 0)
            {
                _grupo = CreateJobObjectW(0, null);
                var limites = new LimitesDoGrupo { Opcoes = 0x2000 };   // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                SetInformationJobObject(_grupo, 9, ref limites, Marshal.SizeOf<LimitesDoGrupo>());
            }
        }
        try
        {
            AssignProcessToJobObject(_grupo, processo.Handle);
        }
        catch (InvalidOperationException)
        {
            // já terminou
        }
    }

    /// <summary>Encerra o programa e os filhos dele e espera saírem, para os arquivos ficarem livres.</summary>
    public static async Task EncerrarAsync(Process processo)
    {
        try
        {
            if (!processo.HasExited)
                processo.Kill(entireProcessTree: true);
            await processo.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));
        }
        catch (Exception e) when (e is InvalidOperationException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            // terminou sozinho, ou o sistema não deixou
        }
    }

    /// <summary>JOBOBJECT_EXTENDED_LIMIT_INFORMATION; só as opções são usadas.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct LimitesDoGrupo
    {
        public long TempoDoProcesso, TempoDoGrupo;
        public uint Opcoes;
        public nuint MenorMemoria, MaiorMemoria;
        public uint Processos;
        public nuint Afinidade;
        public uint Prioridade, Agendamento;
        public ulong Leituras, Gravacoes, Outras, BytesLidos, BytesGravados, BytesOutros;
        public nuint MemoriaDoProcesso, MemoriaDoGrupo, PicoDoProcesso, PicoDoGrupo;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern nint CreateJobObjectW(nint seguranca, string? nome);
    [DllImport("kernel32.dll")] private static extern bool SetInformationJobObject(nint grupo, int classe, ref LimitesDoGrupo dados, int tamanho);
    [DllImport("kernel32.dll")] private static extern bool AssignProcessToJobObject(nint grupo, nint processo);
}
