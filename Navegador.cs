using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace JuniorN;

/// <summary>Um navegador escondido (Edge ou Chrome, o que houver), com um perfil novo e vazio, para abrir a página do projeto. Nada do navegador da pessoa entra aqui.</summary>
public sealed class Navegador : IAsyncDisposable
{
    private static readonly TimeSpan PrazoDaResposta = TimeSpan.FromSeconds(15);
    private readonly Process _processo;
    private readonly ClientWebSocket _canal = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<JsonNode?>> _esperando = new();
    private readonly ConcurrentDictionary<string, string> _pedidos = new();
    private readonly ConcurrentQueue<string> _erros = new(), _avisos = new();
    private readonly SemaphoreSlim _vez = new(1);
    private readonly string _funcoes;
    private string _sessao = "";
    private int _numero;
    private volatile bool _carregou;

    /// <summary>O que responder ao próximo aviso da página; vazio: OK.</summary>
    public string Resposta { get; set; } = "";

    private Navegador(Process processo)
    {
        _processo = processo;
        using var recurso = new StreamReader(typeof(Navegador).Assembly.GetManifestResourceStream("Pagina.js")!);
        _funcoes = recurso.ReadToEnd().Trim();
    }

    /// <summary>O navegador instalado, ou nulo quando não há nenhum que sirva.</summary>
    public static string? Achar()
    {
        if (!OperatingSystem.IsWindows())
            return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(':').SelectMany(p => new[] { "google-chrome", "chromium", "chromium-browser", "microsoft-edge" }.Select(n => Path.Combine(p, n))).FirstOrDefault(File.Exists);
        var pastas = new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.LocalApplicationData }.Select(Environment.GetFolderPath);
        return pastas.SelectMany(p => new[] { Path.Combine(p, @"Microsoft\Edge\Application\msedge.exe"), Path.Combine(p, @"Google\Chrome\Application\chrome.exe") }).FirstOrDefault(File.Exists);
    }

    public static async Task<Navegador> AbrirAsync(string programa, string perfil, CancellationToken cancelado)
    {
        Directory.CreateDirectory(perfil);
        // Sem a placa de vídeo, que está com o modelo
        var processo = Process.Start(new ProcessStartInfo(programa, ["--headless=new", "--remote-debugging-port=0", $"--user-data-dir={perfil}", "--no-first-run", "--no-default-browser-check",
            "--disable-extensions", "--disable-sync", "--disable-background-networking", "--disable-gpu", "--mute-audio", "about:blank"]) { CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true })!;
        Processos.FecharJunto(processo);
        processo.ErrorDataReceived += (_, _) => { };
        processo.OutputDataReceived += (_, _) => { };
        processo.BeginErrorReadLine();
        processo.BeginOutputReadLine();
        var navegador = new Navegador(processo);
        try
        {
            string porta = Path.Combine(perfil, "DevToolsActivePort");
            string[] linhas = [];
            for (var tempo = Stopwatch.StartNew(); linhas.Length < 2; await Task.Delay(50, cancelado))
            {
                if (tempo.Elapsed > PrazoDaResposta)
                    throw new IOException("o navegador não abriu");
                try { linhas = File.Exists(porta) ? File.ReadAllLines(porta) : []; }
                catch (IOException) { }      // ainda está gravando
            }
            await navegador._canal.ConnectAsync(new Uri($"ws://127.0.0.1:{linhas[0]}{linhas[1]}"), cancelado);
            _ = navegador.OuvirAsync();
            await navegador.MandarAsync("Browser.setDownloadBehavior", new JsonObject { ["behavior"] = "deny" });
            var alvo = await navegador.MandarAsync("Target.createTarget", new JsonObject { ["url"] = "about:blank" });
            var ligada = await navegador.MandarAsync("Target.attachToTarget", new JsonObject { ["targetId"] = (string)alvo!["targetId"]!, ["flatten"] = true });
            navegador._sessao = (string)ligada!["sessionId"]!;
            foreach (string parte in new[] { "Page", "Runtime", "Network" })
                await navegador.MandarAsync(parte + ".enable");
            return navegador;
        }
        catch
        {
            await navegador.DisposeAsync();
            throw;
        }
    }

    public Task TamanhoAsync(int largura, int altura) =>
        MandarAsync("Emulation.setDeviceMetricsOverride", new JsonObject { ["width"] = largura, ["height"] = altura, ["deviceScaleFactor"] = 1, ["mobile"] = false });

    public async Task IrAsync(string endereco, CancellationToken cancelado)
    {
        _carregou = false;
        var r = await MandarAsync("Page.navigate", new JsonObject { ["url"] = endereco });
        if ((string?)r?["errorText"] is { } erro)
            throw new IOException($"a página {new Uri(endereco).AbsolutePath} não abriu: {erro}");
        await AssentarAsync(cancelado, chegando: true);
    }

    public async Task RecarregarAsync(CancellationToken cancelado)
    {
        _carregou = false;
        await MandarAsync("Page.reload");
        await AssentarAsync(cancelado, chegando: true);
    }

    /// <summary>Espera a página parar: carregada, e sem pedido em andamento.</summary>
    public async Task AssentarAsync(CancellationToken cancelado, bool chegando = false)
    {
        await Task.Delay(150, cancelado);      // o clique pode estar começando a trocar de página
        for (var tempo = Stopwatch.StartNew(); tempo.Elapsed < TimeSpan.FromSeconds(6) && (chegando && !_carregou || !_pedidos.IsEmpty); )
            await Task.Delay(50, cancelado);
        await Task.Delay(150, cancelado);
    }

    /// <summary>Chama uma função de Pagina.js.</summary>
    public async Task<JsonNode?> ChamarAsync(string funcao, params string[] dados)
    {
        string chamada = $"{_funcoes}.{funcao}({string.Join(", ", dados.Select(d => JsonSerializer.Serialize(d)))})";
        var r = await MandarAsync("Runtime.evaluate", new JsonObject { ["expression"] = chamada, ["returnByValue"] = true });
        if (r?["exceptionDetails"] is { } falha)
            throw new IOException((string?)falha["exception"]?["description"] ?? "a página não respondeu");
        return r?["result"]?["value"];
    }

    public async Task ClicarAsync(double x, double y)
    {
        foreach (string tipo in new[] { "mouseMoved", "mousePressed", "mouseReleased" })
            await MandarAsync("Input.dispatchMouseEvent", new JsonObject { ["type"] = tipo, ["x"] = x, ["y"] = y, ["button"] = tipo == "mouseMoved" ? "none" : "left", ["clickCount"] = tipo == "mouseMoved" ? 0 : 1 });
    }

    public async Task DigitarAsync(string texto)
    {
        // Vazio apaga o que estava selecionado
        if (texto != "")
            await MandarAsync("Input.insertText", new JsonObject { ["text"] = texto });
        else
            foreach (string tipo in new[] { "keyDown", "keyUp" })
                await MandarAsync("Input.dispatchKeyEvent", new JsonObject { ["type"] = tipo, ["key"] = "Delete", ["code"] = "Delete", ["windowsVirtualKeyCode"] = 46 });
    }

    public async Task<string> FotografarAsync()
    {
        var r = await MandarAsync("Page.captureScreenshot", new JsonObject { ["format"] = "png" });
        return "data:image/png;base64," + (string)r!["data"]!;
    }

    /// <summary>Os erros da página desde a última vez.</summary>
    public List<string> TirarErros() => [.. Tirar(_erros).Where(e => !Ignorar(e))];

    /// <summary>Os erros que não são defeito da página.</summary>
    public Func<string, bool> Ignorar { get; set; } = _ => false;

    /// <summary>Os avisos (alert, confirm) que apareceram desde a última vez.</summary>
    public List<string> TirarAvisos() => Tirar(_avisos);

    private static List<string> Tirar(ConcurrentQueue<string> fila)
    {
        var tirados = new List<string>();
        while (fila.TryDequeue(out string? um))
            if (!tirados.Contains(um))
                tirados.Add(um);
        return tirados;
    }

    private async Task<JsonNode?> MandarAsync(string metodo, JsonObject? dados = null)
    {
        int numero = Interlocked.Increment(ref _numero);
        var resposta = _esperando[numero] = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var pedido = new JsonObject { ["id"] = numero, ["method"] = metodo, ["params"] = dados ?? [] };
        if (_sessao != "")
            pedido["sessionId"] = _sessao;
        try
        {
            await _vez.WaitAsync();
            try { await _canal.SendAsync(Encoding.UTF8.GetBytes(pedido.ToJsonString()), WebSocketMessageType.Text, true, CancellationToken.None); }
            finally { _vez.Release(); }
            return await resposta.Task.WaitAsync(PrazoDaResposta);
        }
        catch (Exception e) when (e is TimeoutException or WebSocketException or InvalidOperationException)
        {
            throw new IOException("a página parou de responder");
        }
        finally
        {
            _esperando.TryRemove(numero, out _);
        }
    }

    private async Task OuvirAsync()
    {
        var pedaco = new byte[1 << 16];
        using var mensagem = new MemoryStream();
        try
        {
            while (true)
            {
                var r = await _canal.ReceiveAsync(pedaco, CancellationToken.None);
                if (r.MessageType == WebSocketMessageType.Close)
                    break;
                mensagem.Write(pedaco, 0, r.Count);
                if (!r.EndOfMessage)
                    continue;
                var chegou = JsonNode.Parse(mensagem.GetBuffer().AsSpan(0, (int)mensagem.Length))!;
                mensagem.SetLength(0);
                if (chegou["id"] is { } id)
                {
                    if (_esperando.TryGetValue((int)id, out var quem))
                        _ = chegou["error"] is { } erro ? quem.TrySetException(new IOException((string?)erro["message"])) : quem.TrySetResult(chegou["result"]);
                }
                else
                    Aconteceu((string)chegou["method"]!, chegou["params"]!);
            }
        }
        catch (Exception e) when (e is WebSocketException or ObjectDisposedException or OperationCanceledException or JsonException) { }
        foreach (var quem in _esperando.Values)
            quem.TrySetException(new IOException("o navegador fechou"));
    }

    private void Aconteceu(string oque, JsonNode dados)
    {
        string pedido = (string?)dados["requestId"] ?? "";
        switch (oque)
        {
            case "Page.loadEventFired":
                _carregou = true;
                break;
            case "Page.javascriptDialogOpening":
                string tipo = (string?)dados["type"] ?? "";
                if (tipo != "beforeunload")
                    _avisos.Enqueue((string?)dados["message"] ?? "");
                bool nao = Resposta.Trim().ToLowerInvariant() is "não" or "nao" or "cancelar" or "no";
                var resposta = new JsonObject { ["accept"] = !nao };
                if (tipo == "prompt")
                    resposta["promptText"] = Resposta;
                _ = MandarAsync("Page.handleJavaScriptDialog", resposta).ContinueWith(t => t.Exception, TaskScheduler.Default);
                break;
            case "Runtime.exceptionThrown":
                var falha = dados["exceptionDetails"]!;
                string texto = (string?)falha["exception"]?["description"] ?? (string?)falha["text"] ?? "";
                _erros.Enqueue($"Erro no JavaScript: {Cortar(SemEndereco(texto))}" + ((string?)falha["url"] is { Length: > 0 } onde && !texto.Contains(onde) ? $" ({SemEndereco(onde)}, linha {(int)falha["lineNumber"]! + 1})" : ""));
                break;
            case "Runtime.consoleAPICalled" when (string?)dados["type"] == "error":
                _erros.Enqueue("Erro escrito no console: " + Cortar(string.Join(' ', dados["args"]!.AsArray().Select(a => (string?)a?["description"] ?? a?["value"]?.ToString()))));
                break;
            case "Network.requestWillBeSent" when (string?)dados["type"] is not ("EventSource" or "WebSocket" or "Ping"):
                string pedida = (string?)dados["request"]?["url"] ?? "";
                if (!pedida.EndsWith("/favicon.ico"))
                    _pedidos[pedido] = pedida;
                break;
            case "Network.responseReceived":
                var (situacao, endereco) = ((int)dados["response"]!["status"]!, (string)dados["response"]!["url"]!);
                if (situacao >= 400 && !endereco.EndsWith("/favicon.ico"))
                    _erros.Enqueue($"{SemEndereco(endereco)} respondeu {situacao}");
                break;
            case "Network.loadingFinished":
                _pedidos.TryRemove(pedido, out _);
                break;
            case "Network.loadingFailed":
                if (_pedidos.TryRemove(pedido, out string? perdido) && (bool?)dados["canceled"] != true && !perdido.EndsWith("/favicon.ico"))
                    _erros.Enqueue($"Não carregou {SemEndereco(perdido)}: {(string?)dados["errorText"]}");
                break;
        }
    }

    // A porta muda a cada vez; sem ela, o mesmo erro fica com o mesmo texto
    private static string SemEndereco(string texto) => System.Text.RegularExpressions.Regex.Replace(texto, @"https?://(127\.0\.0\.1|localhost):\d+", "");
    private static string Cortar(string texto) => texto.Length > 600 ? texto[..600] : texto;

    public async ValueTask DisposeAsync()
    {
        await Processos.EncerrarAsync(_processo);
        _canal.Dispose();
        _processo.Dispose();
    }
}
