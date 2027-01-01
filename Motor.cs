using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace NeutrinoDesktop;

/// <summary>A placa agora: memória, uso (%) e temperatura (°C). Total 0 quando não há leitura.</summary>
public sealed record LeituraDaPlaca(int UsadaMb, int TotalMb, int? Uso, int? Graus, string Modelo = "");

/// <summary>Liga e desliga o programa do modelo e diz em que pé ele está.</summary>
public sealed class Motor(Configuracao config)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(2) };
    private static readonly TimeSpan PrazoDaLeitura = TimeSpan.FromSeconds(5), EntreLeituras = TimeSpan.FromSeconds(3);
    private readonly SemaphoreSlim _vez = new(1, 1);
    private Process? _processo;
    private bool _pronto;
    private (LeituraDaPlaca Placa, long Quando)? _ultima;

    public GuardaTermico Calor { get; } = new();

    public bool Pronto => _pronto && Vivo;
    private bool Vivo => _processo is { HasExited: false };

    public async Task<(string Estado, string Motivo, LeituraDaPlaca Placa)> EstadoAsync()
    {
        var placa = await LerPlacaAsync();
        var (estado, motivo) = Pronto ? ("pronto", "")
            : Vivo ? ("ligando", "")
            : !Cabe(placa) ? ("ocupado", "Outro programa está usando a placa")
            : ("desligado", Falta());
        return (estado, motivo, placa);
    }

    // Sem a leitura da placa (total 0), quem diz se coube é o motor
    private static bool Cabe(LeituraDaPlaca placa) => placa.TotalMb == 0 || placa.TotalMb - placa.UsadaMb >= AjusteDaPlaca.Para(placa.TotalMb).LivreMb;

    private string Falta() => !File.Exists(config.Preencher(config.Motor.Programa)) ? "Falta baixar o motor"
        : config.ModeloFaltando.Count > 0 ? "Falta baixar o modelo" : "";

    /// <summary>Abre o motor escolhido. Devolve o motivo quando não dá; vazio quando começou a ligar ou já está ligado.</summary>
    public async Task<string> LigarAsync()
    {
        await _vez.WaitAsync();
        try
        {
            if (Vivo)
                return "";
            var placa = await LerPlacaAsync();
            if (!Cabe(placa))
                return "Outro programa está usando a placa";
            if (Falta() is not "" and var falta)
                return falta;
            _pronto = false;
            _processo = Abrir(config.Preencher(config.Motor.Programa), AjusteDaPlaca.Para(placa.TotalMb));
            _ = EsperarAsync(_processo);
            _ = VigiarOCalorAsync(_processo);
            return "";
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException)
        {
            return $"O motor não abriu: {e.Message}";
        }
        finally
        {
            _vez.Release();
        }
    }

    public async Task DesligarAsync()
    {
        await _vez.WaitAsync();
        try
        {
            if (_processo is not { } processo)
                return;
            _pronto = false;
            Calor.Continuar();      // parado pelo calor, ele não ouviria o aviso para fechar
            // O motor grava no disco o que leu quando é avisado; se não fechar sozinho, é encerrado com os filhos dele
            if (!processo.HasExited)
            {
                Avisar(processo);
                if (!await TerminouAsync(processo, TimeSpan.FromSeconds(10)))
                {
                    processo.Kill(entireProcessTree: true);
                    await TerminouAsync(processo, TimeSpan.FromSeconds(10));
                }
            }
            SoltarConsole();
            _processo = null;      // antes: a tela pergunta o estado enquanto isto acontece
            processo.Dispose();
        }
        finally
        {
            _vez.Release();
        }
    }

    private Process Abrir(string programa, AjusteDaPlaca ajuste)
    {
        string temporario = Path.Combine(Configuracao.Pasta, "tmp");
        Directory.CreateDirectory(temporario);
        var inicio = new ProcessStartInfo(programa)
        {
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(programa)!,
        };
        foreach (string nome in (string[])["TEMP", "TMP", "TMPDIR"])
            inicio.Environment[nome] = temporario;
        foreach (var (nome, valor) in config.Motor.Ambiente)
            inicio.Environment[nome] = config.Preencher(valor).Replace("{PATH}", Environment.GetEnvironmentVariable("PATH"));
        int tokens = config.Contexto > 0 ? config.Contexto : ajuste.Contexto;
        config.Motor.Argumentos.ForEach(a => inicio.ArgumentList.Add(config.Preencher(a).Replace("{contexto}", tokens.ToString()).Replace("{kv}", ajuste.Kv)));
        if (config.LeFotos)
        {
            inicio.ArgumentList.Add("--vision");
            inicio.ArgumentList.Add(config.LeitorDeFotos);
        }

        var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        processo.StandardInput.Close();
        int fins = 0;
        var registro = TextWriter.Synchronized(new StreamWriter(Path.Combine(Configuracao.Pasta, "motor.log")) { AutoFlush = true });
        processo.OutputDataReceived += (_, l) => Anotar(l.Data);
        processo.ErrorDataReceived += (_, l) => Anotar(l.Data);
        processo.BeginOutputReadLine();
        processo.BeginErrorReadLine();
        return processo;

        void Anotar(string? linha)
        {
            if (linha != null)
                registro.WriteLine(linha);
            else if (Interlocked.Increment(ref fins) == 2)   // as duas saídas acabaram
                registro.Dispose();
        }
    }

    // Aqui e não na tela: com a janela minimizada, o relógio da página atrasa
    private async Task VigiarOCalorAsync(Process processo)
    {
        while (_processo == processo && Vivo)
        {
            await Task.Delay(EntreLeituras);
            var placa = _ultima is { } u && Stopwatch.GetElapsedTime(u.Quando) < EntreLeituras ? u.Placa : await LerPlacaAsync();
            if (!config.PausarNoCalor)
                Calor.Continuar();
            else if (_processo == processo && Pronto)
                Calor.Avaliar(processo, placa.Graus);
        }
        if (_processo == processo)
            Calor.Continuar();      // o motor caiu: quem esperava recebe o erro em vez de esperar para sempre
    }

    private async Task EsperarAsync(Process processo)
    {
        for (var inicio = Stopwatch.StartNew(); inicio.Elapsed < TimeSpan.FromMinutes(3);)
        {
            try
            {
                if (_processo != processo || processo.HasExited)
                    return;
                using var resposta = await Http.GetAsync($"http://127.0.0.1:{config.PortaDoMotor}/health");
                if (resposta.IsSuccessStatusCode)
                {
                    _pronto = _processo == processo;
                    return;
                }
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                // ainda carregando
            }
            catch (InvalidOperationException)
            {
                return;   // foi desligado enquanto carregava
            }
            await Task.Delay(500);
        }
        await DesligarAsync();
    }

    /// <summary>A placa, a memória e a velocidade das últimas respostas, para mandar a quem dá suporte. Sem conversas nem caminhos.</summary>
    public async Task<string> DiagnosticoAsync()
    {
        var placa = await LerPlacaAsync();
        string versao = typeof(Motor).Assembly.GetName().Version!.ToString(3), registro = Path.Combine(Configuracao.Pasta, "motor.log");
        var linhas = new List<string> { $"Neutrino Desktop {versao} · {RuntimeInformation.OSDescription} · motor {config.Motor.Nome}", $"Placa: {placa.Modelo}, {placa.UsadaMb} de {placa.TotalMb} MB, {placa.Uso}%, {placa.Graus} °C" };
        if (File.Exists(registro))
        {
            await using var aberto = new FileStream(registro, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var leitor = new StreamReader(aberto);
            var doMotor = (await leitor.ReadToEndAsync()).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string[] inicio = ["[gpu]", "[engine] Ready", "[engine] Long-range", "[startup]", "[error]", "Error"];
            linhas.AddRange(doMotor.Where(l => inicio.Any(l.StartsWith)).Take(8));
            linhas.AddRange(doMotor.Where(l => l.StartsWith("[server]")).TakeLast(6));
        }
        return string.Join('\n', linhas.Where(l => !l.Contains(":\\") && !l.Contains("/home/")));
    }

    private static async Task<bool> TerminouAsync(Process processo, TimeSpan prazo)
    {
        using var limite = new CancellationTokenSource(prazo);
        try
        {
            await processo.WaitForExitAsync(limite.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return processo.HasExited;
        }
    }

    private async Task<LeituraDaPlaca> LerPlacaAsync()
    {
        var placa = await PerguntarDaPlacaAsync();
        _ultima = (placa, Stopwatch.GetTimestamp());
        return placa;
    }

    private static async Task<LeituraDaPlaca> PerguntarDaPlacaAsync()
    {
#if DEBUG
        // Para provar o aquecimento sem esquentar a placa: "usada,total,uso,graus" num arquivo
        if (Environment.GetEnvironmentVariable("NEUTRINO_PLACA") is { } falsa && File.Exists(falsa))
            return (await File.ReadAllTextAsync(falsa)).Split(',') is [var usada, var total, var uso, var graus] ? new(int.Parse(usada), int.Parse(total), int.Parse(uso), int.Parse(graus), "Teste") : new(0, 0, null, null);
#endif
        try
        {
            using var consulta = Process.Start(new ProcessStartInfo("nvidia-smi", "--query-gpu=memory.used,memory.total,utilization.gpu,temperature.gpu,name --format=csv,noheader,nounits")
            {
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            })!;
            Processos.FecharJunto(consulta);
            var valores = (await LerAsync(consulta)).Split('\n')[0].Split(',');
            return new(int.Parse(valores[0]), int.Parse(valores[1]), Opcional(valores[2]), Opcional(valores[3]), valores[4].Replace("NVIDIA ", "").Replace("GeForce ", "").Replace(" GPU", "").Trim());
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or FormatException or IndexOutOfRangeException)
        {
            return new(0, 0, null, null);
        }

        // O driver pode travar, e a tela inteira esperaria por ele
        static async Task<string> LerAsync(Process consulta)
        {
            using var prazo = new CancellationTokenSource(PrazoDaLeitura);
            try
            {
                return await consulta.StandardOutput.ReadToEndAsync(prazo.Token);
            }
            catch (OperationCanceledException)
            {
                await Processos.EncerrarAsync(consulta);
                return "";
            }
        }

        // Há placas que não informam o uso ou a temperatura: vem "[N/A]"
        static int? Opcional(string valor) => double.TryParse(valor, CultureInfo.InvariantCulture, out double numero) ? (int)Math.Round(numero) : null;
    }

    // ---------- avisar o motor para fechar ----------

    // O Ctrl+Break chega a todos do console do motor, inclusive a este programa enquanto está ligado a ele: aqui ele é ignorado
    private static readonly TratadorDoConsole Ignorar = _ => true;

    private static void Avisar(Process processo)
    {
        if (!OperatingSystem.IsWindows())
        {
            kill(processo.Id, 15);   // SIGTERM
            return;
        }
        FreeConsole();
        if (AttachConsole(processo.Id) && SetConsoleCtrlHandler(Ignorar, true))
            GenerateConsoleCtrlEvent(1, 0);   // Ctrl+Break
    }

    private static void SoltarConsole()
    {
        if (OperatingSystem.IsWindows())
            FreeConsole();
    }

    private delegate bool TratadorDoConsole(uint evento);

    [DllImport("kernel32.dll")] private static extern bool AttachConsole(int processo);
    [DllImport("kernel32.dll")] private static extern bool FreeConsole();
    [DllImport("kernel32.dll")] private static extern bool SetConsoleCtrlHandler(TratadorDoConsole tratador, bool incluir);
    [DllImport("kernel32.dll")] private static extern bool GenerateConsoleCtrlEvent(uint evento, uint grupo);
    [DllImport("libc")] private static extern int kill(int processo, int sinal);
}
