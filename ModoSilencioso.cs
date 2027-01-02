using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;

namespace JuniorN;

/// <summary>
/// Baixa o teto do relógio da placa: ela gasta menos, esquenta menos e escreve um pouco mais devagar.
/// Só um administrador pode mudar o relógio. Por isso quem muda é um ajudante aberto com a permissão da pessoa, que devolve a placa
/// ao normal quando o sinal (um arquivo) some ou quando o aplicativo fecha, mesmo se ele cair.
/// </summary>
public sealed class ModoSilencioso
{
    private const string Opcao = "--modo-silencioso";
    // Na RTX 3060 Laptop, 1500 de 2100 MHz: 87 W em vez de 129, e escreve 12% mais devagar
    private const double ParteDoRelogio = 5.0 / 7;
    private static readonly TimeSpan Passo = TimeSpan.FromMilliseconds(500), TempoParaFalhar = TimeSpan.FromSeconds(5), TempoParaVoltar = TimeSpan.FromSeconds(15);
    private static readonly string Sinal = Path.Combine(Configuracao.Pasta, "silencioso.ligado");

    private readonly SemaphoreSlim _vez = new(1);
    private Process? _ajudante;

    public bool Ligado => _ajudante is { HasExited: false } && File.Exists(Sinal);

    /// <summary>Vazio quando deu certo; senão, o motivo.</summary>
    public async Task<string> MudarAsync(bool ligar)
    {
        await _vez.WaitAsync();
        try
        {
            return ligar == Ligado ? "" : ligar ? await LigarAsync() : await DesligarAsync();
        }
        finally
        {
            _vez.Release();
        }
    }

    private async Task<string> LigarAsync()
    {
        if (await MaiorRelogioAsync() is not { } maior)
            return "A placa não informa o relógio";
        await File.WriteAllTextAsync(Sinal, "");
        try
        {
            // A pergunta do sistema segura esta chamada até a pessoa responder
            _ajudante = await Task.Run(() => Process.Start(Ajudante((int)(maior * ParteDoRelogio))));
            // No Linux ela não segura: o ajudante avisa quando a placa aceitou
            if (!OperatingSystem.IsWindows() && await _ajudante!.StandardOutput.ReadLineAsync() == "ligado")
                return "";
            await _ajudante!.WaitForExitAsync().WaitAsync(TempoParaFalhar);
        }
        catch (TimeoutException)
        {
            return "";      // continua aberto: a placa aceitou
        }
        catch (Win32Exception)
        {
            File.Delete(Sinal);
            return "O modo silencioso precisa da permissão de administrador";
        }
        File.Delete(Sinal);
        return _ajudante.ExitCode is 126 or 127 ? "O modo silencioso precisa da permissão de administrador" : "A placa não deixa mudar o relógio";
    }

    private async Task<string> DesligarAsync()
    {
        File.Delete(Sinal);
        try
        {
            if (_ajudante is not null)
                await _ajudante.WaitForExitAsync().WaitAsync(TempoParaVoltar);
            return _ajudante is { ExitCode: not 0 } ? "A placa não voltou ao normal: reinicie o computador" : "";
        }
        catch (TimeoutException)
        {
            return "A placa não voltou ao normal: reinicie o computador";
        }
    }

    private static ProcessStartInfo Ajudante(int mhz)
    {
        string eu = Environment.ProcessId.ToString(CultureInfo.InvariantCulture), teto = mhz.ToString(CultureInfo.InvariantCulture);
        // No Linux o administrador não enxerga o que está dentro do AppImage: o ajudante é um roteiro
        if (!OperatingSystem.IsWindows())
            return new("pkexec", ["sh", "-c", "nvidia-smi -lgc 210,$3 >&2 || exit 1; echo ligado; while [ -e \"$1\" ] && kill -0 $2; do sleep 1; done; nvidia-smi -rgc >&2", "sh", Sinal, eu, teto]) { RedirectStandardOutput = true };
        var inicio = new ProcessStartInfo(Environment.ProcessPath!, [Opcao, Sinal, eu, teto]) { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
#if DEBUG
        if (Simulada is not null)
            inicio.Verb = "";
#endif
        return inicio;
    }

    /// <summary>O trabalho do ajudante no Windows; nulo quando o programa foi aberto para outra coisa. Roda como administrador: só lê o sinal, nunca grava.</summary>
    public static int? Atender(string[] argumentos)
    {
        if (argumentos is not [Opcao, var sinal, var id, var teto])
            return null;
        try
        {
            using var aplicativo = Process.GetProcessById(int.Parse(id, CultureInfo.InvariantCulture));
            if (Rodar("-lgc", $"210,{int.Parse(teto, CultureInfo.InvariantCulture)}") != 0)
                return 1;
            while (File.Exists(sinal) && !aplicativo.WaitForExit(Passo)) { }
            return Rodar("-rgc");
        }
        catch (Exception e) when (e is ArgumentException or FormatException or Win32Exception)
        {
            return 1;
        }
    }

    private static int Rodar(params string[] argumentos)
    {
        using var programa = Process.Start(new ProcessStartInfo(NvidiaSmi, argumentos) { CreateNoWindow = true })!;
        programa.WaitForExit();
        return programa.ExitCode;
    }

    private static async Task<int?> MaiorRelogioAsync()
    {
        Process? consulta = null;
        try
        {
            consulta = Process.Start(new ProcessStartInfo(NvidiaSmi, "--query-gpu=clocks.max.sm --format=csv,noheader,nounits") { CreateNoWindow = true, RedirectStandardOutput = true })!;
            Processos.FecharJunto(consulta);
            string lido = await consulta.StandardOutput.ReadToEndAsync().WaitAsync(TempoParaFalhar);
            return int.TryParse(lido.Split('\n')[0], CultureInfo.InvariantCulture, out int mhz) ? mhz : null;
        }
        catch (Exception e) when (e is Win32Exception or TimeoutException)
        {
            return null;
        }
        finally
        {
            if (consulta is not null)
                await Processos.EncerrarAsync(consulta);
            consulta?.Dispose();
        }
    }

    // O caminho inteiro: como administrador, não se abre um programa pelo nome
    private static string NvidiaSmi =>
#if DEBUG
        Simulada ??
#endif
        (OperatingSystem.IsWindows() ? Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe") : "nvidia-smi");

#if DEBUG
    // Para provar sem administrador e sem mexer na placa
    private static string? Simulada => Environment.GetEnvironmentVariable("NEUTRINO_SMI");
#endif
}
