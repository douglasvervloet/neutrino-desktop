using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NeutrinoDesktop;

/// <summary>
/// Proteção da placa num trabalho longo: 87 °C ou mais por 30 s seguidos param o motor onde está, e ele continua sozinho quando a placa volta a 78 °C.
/// A folga entre as duas evita ficar ligando e desligando. São os mesmos números do BNT Editor.
/// </summary>
public sealed class GuardaTermico
{
    public const int Pausa = 87, Volta = 78;
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(30);

    private readonly Lock _vez = new();
    private Process? _parado;
    private long? _quenteDesde;
    private TaskCompletionSource? _esfriou;      // existe só enquanto está parado

    public bool Resfriando { get { lock (_vez) return _parado != null; } }

    /// <summary>Uma leitura da placa com o motor ligado. Sem leitura, a contagem recomeça; parado, continua parado.</summary>
    public void Avaliar(Process processo, int? graus)
    {
        lock (_vez)
        {
            if (_parado != null)
            {
                if (graus <= Volta)
                    Continuar();
                return;
            }
            if (graus is not >= Pausa)
            {
                _quenteDesde = null;
                return;
            }
            _quenteDesde ??= Stopwatch.GetTimestamp();
            if (Stopwatch.GetElapsedTime(_quenteDesde.Value) < Espera)
                return;
            _parado = processo;
            _esfriou = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Mandar(processo, NtSuspendProcess, 19);   // SIGSTOP
        }
    }

    /// <summary>Solta o motor: a placa esfriou, a pessoa mandou continuar ou o motor vai ser desligado. A contagem recomeça.</summary>
    public void Continuar()
    {
        lock (_vez)
        {
            _quenteDesde = null;
            if (_parado is not { } processo)
                return;
            _parado = null;
            Mandar(processo, NtResumeProcess, 18);    // SIGCONT
            _esfriou?.TrySetResult();
            _esfriou = null;
        }
    }

    /// <summary>O pedido novo espera a placa esfriar: há motor que trabalha num programa filho, que a parada não alcança.</summary>
    public Task EsperarAsync(CancellationToken cancelado)
    {
        lock (_vez)
            return _esfriou?.Task.WaitAsync(cancelado) ?? Task.CompletedTask;
    }

    private static void Mandar(Process processo, Func<nint, int> noWindows, int sinalNoLinux)
    {
        try
        {
            if (OperatingSystem.IsWindows())
                noWindows(processo.Handle);
            else
                kill(processo.Id, sinalNoLinux);
        }
        catch (InvalidOperationException)
        {
            // já terminou
        }
    }

    [DllImport("ntdll.dll")] private static extern int NtSuspendProcess(nint processo);
    [DllImport("ntdll.dll")] private static extern int NtResumeProcess(nint processo);
    [DllImport("libc")] private static extern int kill(int processo, int sinal);
}
