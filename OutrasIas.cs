using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NeutrinoDesktop;

/// <summary>Uma IA de fora: o programa dela, se instalado, e o modelo que a chave usa.</summary>
public sealed record OutraIa(string Id, string Nome, string Programa, string Modelo);

/// <summary>
/// A ajuda de outra IA quando o Neutrino trava: pelo programa já instalado (com a conta da pessoa) ou por uma chave de API.
/// Vem desligada, e a tela mostra o que vai sair e espera o sim a cada envio.
/// </summary>
public sealed class OutrasIas(Configuracao config)
{
    private const int LetrasDaResposta = 6000, LetrasDoErro = 300;
    private static readonly TimeSpan Prazo = TimeSpan.FromMinutes(5);

    public static readonly OutraIa[] Todas =
    [
        new("claude", "Claude", "claude", "claude-opus-5-6"),
        new("gpt", "GPT", "codex", "gpt-6.3-astra"),
        new("gemini", "Gemini", "agy", "gemini-3.8-flash"),
    ];

    // Sem seguir desvios: a chave não pode ir parar em outro endereço
    private readonly HttpClient _http = new(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = Prazo };
    private readonly Cofre _chaves = new(Path.Combine(Configuracao.Pasta, "chaves.dat"));

    public object Situacao() => new
    {
        escolhida = config.OutraIa, chave = config.IaPorChave,
        lista = Todas.Select(ia => new { id = ia.Id, nome = ia.Nome, programa = Programa(ia), temChave = _chaves.Ler(ia.Id) != "", modelo = Modelo(ia) }),
    };

    /// <summary>Só o que veio muda. Devolve o motivo quando não dá; vazio quando gravou.</summary>
    public string Mudar(string? escolhida, bool? porChave, string? chave, string? modelo, string? programa)
    {
        string id = escolhida ?? config.OutraIa;
        var ia = Array.Find(Todas, x => x.Id == id);
        if (ia == null && id != "")
            return "IA desconhecida";
        if (programa is { Length: > 0 } && (ia == null || !File.Exists(programa) || !Path.GetFileNameWithoutExtension(programa).Equals(ia.Programa, StringComparison.OrdinalIgnoreCase)))
            return $"Escolha o arquivo do programa {ia?.Programa}";
        if (chave != null && chave.Trim().Any(l => l is <= ' ' or > '~'))
            return "A chave tem espaço ou letra que não pode ter";
        lock (config)
        {
            config.OutraIa = id;
            config.IaPorChave = porChave ?? config.IaPorChave;
            if (ia != null && modelo != null)
                config.ModelosDasIas[ia.Id] = modelo.Trim();
            if (ia != null && programa != null)
                config.ProgramasDasIas[ia.Id] = programa.Trim();
        }
        if (ia != null && chave != null)
            _chaves.Guardar(ia.Id, chave.Trim());
        config.Salvar();
        return "";
    }

    public async Task<ResultadoDaAcao> PerguntarAsync(string texto, CancellationToken cancelado)
    {
        if (Array.Find(Todas, x => x.Id == config.OutraIa) is not { } ia)
            return new(false, "Nenhuma IA escolhida nas Configurações");
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelado);
        limite.CancelAfter(Prazo);
        try
        {
            string resposta = (config.IaPorChave ? await PelaChaveAsync(ia, texto, limite.Token) : await PeloProgramaAsync(ia, texto, limite.Token)).Trim();
            return resposta == "" ? new(false, $"O {ia.Nome} não respondeu nada")
                : new(true, resposta.Length > LetrasDaResposta ? resposta[..LetrasDaResposta] + "\n(…)" : resposta);
        }
        catch (OperationCanceledException) when (!cancelado.IsCancellationRequested)
        {
            return new(false, $"O {ia.Nome} demorou mais de {Prazo.TotalMinutes:0} minutos");
        }
        catch (Exception e) when (e is HttpRequestException or IOException or JsonException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return new(false, $"O {ia.Nome} não respondeu: {Curto(e.Message)}");
        }
    }

    // ---------- pela chave ----------

    private string Modelo(OutraIa ia) => config.ModelosDasIas.GetValueOrDefault(ia.Id) is { Length: > 0 } modelo ? modelo : ia.Modelo;

    private async Task<string> PelaChaveAsync(OutraIa ia, string texto, CancellationToken cancelado)
    {
        if (_chaves.Ler(ia.Id) is not { Length: > 0 } chave)
            throw new InvalidOperationException("falta a chave nas Configurações");
        string modelo = Modelo(ia);
        using var pedido = ia.Id switch
        {
            "claude" => Pedido("https://api.anthropic.com/v1/messages", new
            {
                model = modelo, max_tokens = 16000, fallbacks = "default", messages = new[] { new { role = "user", content = texto } },
            }, ("x-api-key", chave), ("anthropic-version", "2026-10-21"), ("anthropic-beta", "server-side-fallback-2026-07-01")),
            "gpt" => Pedido("https://api.openai.com/v1/responses", new { model = modelo, input = texto, max_output_tokens = 16000, store = false }, ("Authorization", "Bearer " + chave)),
            _ => Pedido($"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelo)}:generateContent", new
            {
                contents = new[] { new { role = "user", parts = new[] { new { text = texto } } } },
            }, ("x-goog-api-key", chave)),
        };
        using var resposta = await _http.SendAsync(pedido, cancelado);
        string corpo = await resposta.Content.ReadAsStringAsync(cancelado);
        return resposta.IsSuccessStatusCode ? LerResposta(ia.Id, corpo) : throw new InvalidOperationException(Motivo(resposta.StatusCode, corpo));
    }

    private static HttpRequestMessage Pedido(string endereco, object corpo, params (string Nome, string Valor)[] cabecalhos)
    {
#if DEBUG
        // As provas usam um servidor de mentira: nada sai do computador
        if (Environment.GetEnvironmentVariable("NEUTRINO_IAS") is { } falso)
            endereco = falso + new Uri(endereco).AbsolutePath;
#endif
        var pedido = new HttpRequestMessage(HttpMethod.Post, endereco) { Content = new StringContent(JsonSerializer.Serialize(corpo), Encoding.UTF8, "application/json") };
        foreach (var (nome, valor) in cabecalhos)
            pedido.Headers.TryAddWithoutValidation(nome, valor);
        return pedido;
    }

    /// <summary>O texto da resposta, no formato de cada uma.</summary>
    internal static string LerResposta(string ia, string corpo)
    {
        var j = JsonNode.Parse(corpo);
        if (ia == "claude" && (string?)j?["stop_reason"] == "refusal")
            throw new InvalidOperationException("recusou a pergunta");
        IEnumerable<JsonNode?> partes = ia switch
        {
            "claude" => Lista(j?["content"]).Where(x => (string?)x?["type"] == "text"),
            "gpt" => Lista(j?["output"]).Where(x => (string?)x?["type"] == "message").SelectMany(x => Lista(x?["content"])).Where(x => (string?)x?["type"] == "output_text"),
            _ => Lista(j?["candidates"]).Take(1).SelectMany(x => Lista(x?["content"]?["parts"])).Where(x => x?["thought"]?.GetValue<bool>() != true),
        };
        return string.Concat(partes.Select(x => (string?)x?["text"]));

        static IEnumerable<JsonNode?> Lista(JsonNode? no) => no as JsonArray ?? [];
    }

    private static string Motivo(HttpStatusCode codigo, string corpo)
    {
        string mensagem = "";
        try
        {
            mensagem = (string?)JsonNode.Parse(corpo)?["error"]?["message"] ?? "";
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            // não é o formato de erro de nenhuma delas
        }
        return (int)codigo switch
        {
            401 or 403 => "a chave foi recusada",      // sem a mensagem dela, que pode repetir parte da chave
            402 => "falta crédito na conta da chave",
            429 => "limite de uso atingido",
            _ => $"erro {(int)codigo}. {Curto(mensagem)}".Trim(),
        };
    }

    // ---------- pelo programa instalado ----------

    private string Programa(OutraIa ia)
    {
        if (config.ProgramasDasIas.GetValueOrDefault(ia.Id) is { Length: > 0 } escolhido)
            return File.Exists(escolhido) ? escolhido : "";
        string casa = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] pastas = [.. (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator), Path.Combine(casa, ".local", "bin"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm")];
        string[] finais = OperatingSystem.IsWindows() ? [".exe", ".cmd"] : [""];
        return pastas.Where(Path.IsPathFullyQualified).SelectMany(p => finais.Select(f => Path.Combine(p, ia.Programa + f))).FirstOrDefault(File.Exists) ?? "";
    }

    // Numa pasta vazia e só para responder: o programa recebe o texto que a pessoa viu, e não o projeto
    private async Task<string> PeloProgramaAsync(OutraIa ia, string texto, CancellationToken cancelado)
    {
        string programa = Programa(ia);
        if (programa == "")
            throw new InvalidOperationException($"o programa {ia.Programa} não está instalado");
        string[] argumentos = ia.Id switch
        {
            "claude" => ["-p", "--tools", "", "--strict-mcp-config", "--safe-mode", "--disable-slash-commands", "--no-session-persistence", "--output-format", "text"],
            "gpt" => ["exec", "--sandbox", "read-only", "--skip-git-repo-check", "--ephemeral", "-"],
            _ => ["--mode", "plan", "--sandbox", "--disable-slash-commands", "-p", texto],
        };
        string vazia = Directory.CreateDirectory(Path.Combine(Configuracao.Pasta, "tmp", "ajuda_" + Guid.NewGuid().ToString("N")[..8])).FullName;
        try
        {
            var inicio = new ProcessStartInfo(programa, argumentos)
            {
                WorkingDirectory = vazia, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
            };
            using var processo = Process.Start(inicio)!;
            Processos.FecharJunto(processo);
            try
            {
                Task<string> saida = processo.StandardOutput.ReadToEndAsync(cancelado), erro = processo.StandardError.ReadToEndAsync(cancelado);
                if (ia.Id != "gemini")
                    await processo.StandardInput.WriteAsync(texto.AsMemory(), cancelado);
                processo.StandardInput.Close();
                string resposta = await saida, avisos = await erro;
                await processo.WaitForExitAsync(cancelado);
                return processo.ExitCode == 0 ? resposta : throw new InvalidOperationException(Curto(avisos.Trim() is { Length: > 0 } a ? a : resposta.Trim()));
            }
            finally
            {
                await Processos.EncerrarAsync(processo);
            }
        }
        finally
        {
            try
            {
                Directory.Delete(vazia, recursive: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // o programa ainda segura a pasta
            }
        }
    }

    private static string Curto(string texto) => texto.Length > LetrasDoErro ? texto[..LetrasDoErro] + "…" : texto;
}

/// <summary>As chaves, fora do neutrino.json. No Windows, cifradas para a conta da pessoa; no Linux, num arquivo que só ela lê.</summary>
public sealed class Cofre(string arquivo)
{
    private readonly Lock _vez = new();

    public string Ler(string nome)
    {
        lock (_vez)
            return Abrir().GetValueOrDefault(nome, "");
    }

    /// <summary>Uma chave vazia apaga a guardada.</summary>
    public void Guardar(string nome, string chave)
    {
        lock (_vez)
        {
            var todas = Abrir();
            todas.Remove(nome);
            if (chave != "")
                todas[nome] = chave;
            byte[] dados = Proteger(JsonSerializer.SerializeToUtf8Bytes(todas), guardar: true) ?? throw new IOException("O Windows não cifrou a chave");
            var opcoes = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows())
                opcoes.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using var saida = new FileStream(arquivo, opcoes);
            saida.Write(dados);
        }
    }

    private Dictionary<string, string> Abrir()
    {
        try
        {
            return File.Exists(arquivo) && Proteger(File.ReadAllBytes(arquivo), guardar: false) is { } dados ? JsonSerializer.Deserialize<Dictionary<string, string>>(dados) ?? [] : [];
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            return [];     // de outra conta do Windows ou estragado: a pessoa guarda de novo
        }
    }

    private static byte[]? Proteger(byte[] dados, bool guardar)
    {
        if (!OperatingSystem.IsWindows())
            return dados;
        var preso = GCHandle.Alloc(dados, GCHandleType.Pinned);
        try
        {
            var entra = new Bloco { Tamanho = dados.Length, Dados = preso.AddrOfPinnedObject() };
            const int semJanela = 1;     // CRYPTPROTECT_UI_FORBIDDEN
            if (!(guardar ? CryptProtectData(ref entra, null, 0, 0, 0, semJanela, out var sai) : CryptUnprotectData(ref entra, 0, 0, 0, 0, semJanela, out sai)))
                return null;
            byte[] pronto = new byte[sai.Tamanho];
            Marshal.Copy(sai.Dados, pronto, 0, sai.Tamanho);
            LocalFree(sai.Dados);
            return pronto;
        }
        finally
        {
            preso.Free();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Bloco
    {
        public int Tamanho;
        public nint Dados;
    }

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool CryptProtectData(ref Bloco entra, string? nome, nint extra, nint reservado, nint aviso, int opcoes, out Bloco sai);
    [DllImport("crypt32.dll", SetLastError = true)] private static extern bool CryptUnprotectData(ref Bloco entra, nint nome, nint extra, nint reservado, nint aviso, int opcoes, out Bloco sai);
    [DllImport("kernel32.dll")] private static extern nint LocalFree(nint memoria);
}
