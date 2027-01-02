using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace JuniorN;

/// <summary>Um servidor sem página: liga uma cópia sem os dados da pessoa, faz os pedidos um depois do outro e confere as respostas.</summary>
public static partial class ApiDoProjeto
{
    private const int MaximoDePedidos = 30, LetrasDaResposta = 700;
    private static readonly string[] DePagina = [".html", ".htm", ".cshtml", ".vbhtml", ".razor", ".jinja", ".jinja2", ".ejs", ".hbs", ".pug"];

    /// <summary>"Cabecalhos" são linhas "Nome: valor"; "Contem", os textos que a resposta precisa ter.</summary>
    private sealed record Pedido(string? Metodo, string? Caminho, JsonNode? Corpo, string[]? Cabecalhos, int? Status, string[]? Contem);

    [GeneratedRegex(@"text/html|<html|<!doctype|render_template|MapRazorPages|MapBlazorHub|MapRazorComponents|AddControllersWithViews|UseStaticFiles|express\.static", RegexOptions.IgnoreCase)]
    private static partial Regex ComPagina();

    // {2.token}: o campo "token" da resposta do 2º pedido
    [GeneratedRegex(@"\{(?<vez>\d+)\.(?<campo>[\w.]+)\}")]
    private static partial Regex DeUmaResposta();

    /// <summary>O projeto liga um servidor e nenhum arquivo dele mostra página.</summary>
    public static bool Serve(string raiz, IEnumerable<FileInfo> arquivos) => PaginaDoProjeto.Achar(raiz) is { Programa: not "" }
        && !arquivos.Any(a => DePagina.Contains(a.Extension.ToLowerInvariant()) || a.Length < 1 << 20 && a.Extension is ".cs" or ".vb" or ".py" or ".js" or ".mjs" or ".ts" && ComPagina().IsMatch(File.ReadAllText(a.FullName)));

    /// <summary>Só liga e vê se atende.</summary>
    public static Task<ResultadoDaAcao> OlharAsync(string raiz, IEnumerable<FileInfo> arquivos, string copia, CancellationToken cancelado) =>
        LigarAsync(raiz, arquivos, copia, (_, _) => Task.FromResult(new ResultadoDaAcao(true, "")), cancelado);

    public static Task<ResultadoDaAcao> ChamarAsync(string raiz, IEnumerable<FileInfo> arquivos, string copia, string texto, CancellationToken cancelado)
    {
        Pedido[] pedidos;
        try
        {
            pedidos = JsonSerializer.Deserialize<Pedido[]>(texto, JsonSerializerOptions.Web) ?? [];
        }
        catch (JsonException)
        {
            return Task.FromResult(new ResultadoDaAcao(false, "os pedidos não estão no formato certo"));
        }
        if (pedidos.Length is 0 or > MaximoDePedidos)
            return Task.FromResult(new ResultadoDaAcao(false, $"mande de 1 a {MaximoDePedidos} pedidos"));
        if (pedidos.Any(p => p.Caminho?.StartsWith('/') != true || p.Caminho.StartsWith("//")))
            return Task.FromResult(new ResultadoDaAcao(false, "o caminho começa com uma barra, como /clientes/1, sem o endereço do servidor"));
        if (pedidos.All(p => p.Status is null && p.Contem is not { Length: > 0 }))
            return Task.FromResult(new ResultadoDaAcao(false, "nenhum pedido diz o que esperar: ponha o status ou o que a resposta deve conter"));
        if (pedidos.FirstOrDefault(p => !(p.Metodo ?? "GET").Trim().All(char.IsAsciiLetter) || p.Metodo?.Trim() == "" || !Uri.TryCreate(p.Caminho, UriKind.Relative, out _)) is { } ruim)
            return Task.FromResult(new ResultadoDaAcao(false, $"o pedido \"{ruim.Metodo} {ruim.Caminho}\" não está no formato certo"));
        if (PaginaDoProjeto.Achar(raiz) is { Programa: "dotnet" } jeito && !Compilado(raiz, jeito, arquivos))
            return Task.FromResult(new ResultadoDaAcao(false, "o código mudou e ainda não foi compilado: compile (conferir) antes de chamar a API"));
        return LigarAsync(raiz, arquivos, copia, (endereco, escrito) => FazerAsync(pedidos, endereco, escrito, cancelado), cancelado);
    }

    private static bool Compilado(string raiz, PaginaDoProjeto.Jeito jeito, IEnumerable<FileInfo> arquivos) => jeito.Dados.Length > 0
        && File.GetLastWriteTimeUtc(Path.Combine(raiz, jeito.Dados[0])) is var pronto && !arquivos.Any(a => a.Extension is ".cs" or ".vb" or ".csproj" or ".vbproj" && a.LastWriteTimeUtc > pronto);

    private static async Task<ResultadoDaAcao> LigarAsync(string raiz, IEnumerable<FileInfo> arquivos, string copia, Func<string, Func<string>, Task<ResultadoDaAcao>> usar, CancellationToken cancelado)
    {
        if (PaginaDoProjeto.Achar(raiz) is not { Programa: not "" } jeito)
            return new(false, "o projeto não liga um servidor");
        return jeito.Dados.Length == 0 ? new(true, "") : await PaginaDoProjeto.LigarAsync(raiz, jeito, arquivos, copia, semInternet: true, usar, cancelado);
    }

    private static async Task<ResultadoDaAcao> FazerAsync(Pedido[] pedidos, string endereco, Func<string> escrito, CancellationToken cancelado)
    {
        using var cliente = new HttpClient(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false }) { BaseAddress = new Uri(endereco), Timeout = TimeSpan.FromSeconds(15) };
        var respostas = new List<JsonNode?>();
        var relato = new StringBuilder();
        bool certo = true, quebrou = false;
        foreach (var p in pedidos)
        {
            string caminho = Trocar(p.Caminho!, Uri.EscapeDataString), metodo = (p.Metodo ?? "GET").Trim().ToUpperInvariant();
            using var mensagem = new HttpRequestMessage(new HttpMethod(metodo), caminho);
            if (p.Corpo is not null)
                mensagem.Content = new StringContent((p.Corpo is JsonValue v && v.TryGetValue(out string? cru) ? Trocar(cru, s => cru.TrimStart() is ['{' or '[', ..] ? JsonEncodedText.Encode(s).ToString() : s) : Trocar(p.Corpo.ToJsonString(), s => JsonEncodedText.Encode(s).ToString())), Encoding.UTF8, "application/json");
            foreach (string linha in p.Cabecalhos ?? [])
                if (linha.Split(':', 2) is [var nome, var valor])
                {
                    if (nome.Trim().Equals("Content-Type", StringComparison.OrdinalIgnoreCase) && mensagem.Content is not null)
                        mensagem.Content.Headers.Remove("Content-Type");
                    if (!mensagem.Headers.TryAddWithoutValidation(nome.Trim(), Trocar(valor.Trim(), s => s)))
                        mensagem.Content?.Headers.TryAddWithoutValidation(nome.Trim(), Trocar(valor.Trim(), s => s));
                }
            List<string> defeitos = [];
            string corpo = "", situacao = "sem resposta";
            try
            {
                using var resposta = await cliente.SendAsync(mensagem, cancelado);
                corpo = await resposta.Content.ReadAsStringAsync(cancelado);
                int status = (int)resposta.StatusCode;
                situacao = status.ToString();
                quebrou |= status >= 500;
                if (p.Status is { } esperado ? esperado != status : status >= 500)
                    defeitos.Add(p.Status is { } s ? $"o status devia ser {s}" : "o servidor quebrou");
                defeitos.AddRange((p.Contem ?? []).Select(c => Trocar(c, s => s)).Where(c => !corpo.Contains(c, StringComparison.OrdinalIgnoreCase) && !Legivel(corpo).Contains(c, StringComparison.OrdinalIgnoreCase)).Select(c => $"a resposta não tem \"{c}\""));
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !cancelado.IsCancellationRequested)
            {
                (quebrou, situacao) = (true, "sem resposta");
                defeitos.Add(e is TaskCanceledException ? "não respondeu em 15 segundos" : "o servidor cortou a ligação");
            }
            respostas.Add(Ler(corpo));
            certo &= defeitos.Count == 0;
            string mostrado = Legivel(corpo);
            relato.Append($"{respostas.Count}. {(defeitos.Count == 0 ? "" : $"ERRADO, {string.Join("; ", defeitos)}: ")}{metodo} {caminho} respondeu {situacao}{(mostrado == "" ? "" : ": " + (mostrado.Length > LetrasDaResposta ? mostrado[..LetrasDaResposta] + " (…)" : mostrado))}\n");
        }
        if (quebrou)
            relato.Append($"\nO servidor escreveu:\n{escrito()}\n(Esta cópia não acessa a internet nem outros sistemas.)");
        return new(certo, relato.ToString().TrimEnd());

        string Trocar(string texto, Func<string, string> ajustar) => DeUmaResposta().Replace(texto, m =>
        {
            _ = int.TryParse(m.Groups["vez"].Value, out int vez);
            var no = vez >= 1 && vez <= respostas.Count ? respostas[vez - 1] : null;
            foreach (string campo in m.Groups["campo"].Value.Split('.'))
                no = no is JsonArray lista && int.TryParse(campo, out int i) ? i < lista.Count ? lista[i] : null : (no as JsonObject)?[campo];
            return no is null ? m.Value : ajustar(no is JsonValue v && v.TryGetValue(out string? cru) ? cru : no.ToJsonString());
        });
    }

    private static JsonNode? Ler(string corpo)
    {
        try
        {
            return corpo == "" ? null : JsonNode.Parse(corpo, new JsonNodeOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // "Jo\u00e3o" vira "João"
    private static string Legivel(string corpo) => Ler(corpo)?.ToJsonString(new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }) ?? corpo.Trim();
}
