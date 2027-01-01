using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>A pesquisa na internet, só quando a pessoa a liga na conversa: procura pelo DuckDuckGo e lê páginas públicas como texto.</summary>
public sealed partial class Internet
{
    private const int Resultados = 6, LetrasDaPagina = 9000, PaginasDoErro = 2, LetrasPorPaginaDoErro = 3500, TrechosDaMicrosoft = 4, LetrasPorTrecho = 1800, MaximoDaPagina = 3 << 20;

    private const string BuscaDaMicrosoft = "https://learn.microsoft.com/api/mcp";

    private sealed record Resultado(string Titulo, string Link, string Resumo);

    private readonly HttpClient _http = new(new SocketsHttpHandler
    {
        ConnectCallback = ConectarAsync,
        MaxAutomaticRedirections = 5,
        AutomaticDecompression = DecompressionMethods.All,
        UseProxy = false,     // por um proxy, a conferência do endereço não valeria
    })
    { Timeout = TimeSpan.FromSeconds(20) };

    public Internet() => _http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; neutrino-desktop)");

    [GeneratedRegex("<a[^>]*class=\"result__a\"[^>]*href=\"([^\"]+)\"[^>]*>(.*?)</a>(.*?)(?=<a[^>]*class=\"result__a\"|$)", RegexOptions.Singleline)]
    private static partial Regex Achado();

    [GeneratedRegex("class=\"result__snippet\"[^>]*>(.*?)</a>", RegexOptions.Singleline)]
    private static partial Regex Resumo();

    [GeneratedRegex("<(script|style|noscript|svg|template|nav|header|footer|form|iframe)\\b.*?</\\1\\s*>|<!--.*?-->", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex ForaDoTexto();

    [GeneratedRegex("</?(p|div|br|li|tr|h[1-6]|section|article|ul|ol|table|pre|blockquote)\\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex QuebraDeLinha();

    // "CS0234 Color", "NETSDK1045" ou "SqliteException ..."; as exceções do Java trazem o nome inteiro
    [GeneratedRegex(@"^(?:CS|BC|FS|NU|CA|MSB|NETSDK|WFO?|AVLN)\d+\b|^(?!javax?\.)[\w.]+Exception\b")]
    private static partial Regex DoDotnet();

    [GeneratedRegex("<main\\b.*</main\\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Principal();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Marca();

    [GeneratedRegex("<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Titulo();

    public Task<ResultadoDaAcao> FazerAsync(string nome, string valor, CancellationToken cancelado) =>
        TentarAsync(() => nome == "pesquisar" ? PesquisarAsync(valor, cancelado) : AbrirAsync(valor, null, LetrasDaPagina, cancelado), cancelado);

    /// <summary>Procura um erro só nos sites confiáveis e devolve o texto das primeiras páginas.</summary>
    public Task<ResultadoDaAcao> PesquisarErroAsync(string erro, IReadOnlyCollection<string> sites, CancellationToken cancelado) => TentarAsync(async () =>
    {
        if (sites.Count == 0)
            return new(false, "a lista de sites confiáveis está vazia");
        if (DoDotnet().IsMatch(erro) && SitesConfiaveis.Confia(new Uri(BuscaDaMicrosoft), sites)
            && await TentarAsync(() => PesquisarNaMicrosoftAsync(erro, sites, cancelado), cancelado) is { Ok: true } daMicrosoft)
            return daMicrosoft;
        var achados = await BuscarAsync($"{erro} ({string.Join(" OR ", sites.Select(s => "site:" + s))})", cancelado);
        var texto = new StringBuilder();
        int lidas = 0;
        foreach (var achado in achados.Where(a => Uri.TryCreate(a.Link, UriKind.Absolute, out var link) && SitesConfiaveis.Confia(link, sites)))
        {
            var pagina = await TentarAsync(() => AbrirAsync(achado.Link, sites, LetrasPorPaginaDoErro, cancelado), cancelado);
            if (!pagina.Ok)
                continue;
            texto.Append($"{achado.Link}\n{pagina.Texto}\n\n");
            if (++lidas == PaginasDoErro)
                break;
        }
        return lidas > 0 ? new(true, texto.ToString().TrimEnd()) : new(false, "nada encontrado nos sites confiáveis");
    }, cancelado);

    // A busca da documentação da Microsoft, feita para programas (MCP) e sem chave: já devolve os trechos, sem precisar abrir as páginas
    private async Task<ResultadoDaAcao> PesquisarNaMicrosoftAsync(string erro, IReadOnlyCollection<string> sites, CancellationToken cancelado)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Post, BuscaDaMicrosoft)
        {
            Content = JsonContent.Create(new { jsonrpc = "2.0", id = 1, method = "tools/call", @params = new { name = "microsoft_docs_search", arguments = new { query = erro } } }),
        };
        pedido.Headers.Accept.ParseAdd("application/json");
        pedido.Headers.Accept.ParseAdd("text/event-stream");
        string corpo = await EnviarAsync(pedido, sites, cancelado);
        string dados = corpo.Split('\n').FirstOrDefault(l => l.StartsWith("data:"))?[5..] ?? corpo;
        try
        {
            using var resposta = JsonDocument.Parse(dados);
            using var achados = JsonDocument.Parse(resposta.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
            var trechos = achados.RootElement.GetProperty("results").EnumerateArray()
                .Select(r => (Link: r.GetProperty("contentUrl").GetString()!, Texto: r.GetProperty("content").GetString()!))
                .Where(r => Uri.TryCreate(r.Link, UriKind.Absolute, out var link) && SitesConfiaveis.Confia(link, sites))
                .DistinctBy(r => r.Link.Split('#')[0]).OrderByDescending(r => r.Link.Contains("/dotnet/")).Take(TrechosDaMicrosoft)
                .Select(r => $"{r.Link}\n{(r.Texto.Length > LetrasPorTrecho ? r.Texto[..LetrasPorTrecho] + "\n(cortado)" : r.Texto)}").ToList();
            return trechos.Count > 0 ? new(true, string.Join("\n\n", trechos)) : new(false, "nada encontrado");
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException or ArgumentNullException)
        {
            return new(false, "a busca da Microsoft respondeu de outro jeito");
        }
    }

    private static async Task<ResultadoDaAcao> TentarAsync(Func<Task<ResultadoDaAcao>> fazer, CancellationToken cancelado)
    {
        try
        {
            return await fazer();
        }
        catch (Exception e) when (e is HttpRequestException or IOException or UriFormatException or InvalidOperationException or NotSupportedException
            || e is TaskCanceledException && !cancelado.IsCancellationRequested)
        {
            return new(false, e is TaskCanceledException ? "a página demorou demais" : e.Message);
        }
    }

    private async Task<ResultadoDaAcao> PesquisarAsync(string procura, CancellationToken cancelado)
    {
        var achados = await BuscarAsync(procura, cancelado);
        return achados.Count > 0 ? new(true, string.Join("\n\n", achados.Select(a => $"{a.Titulo}\n{a.Link}\n{a.Resumo}"))) : new(false, "nada encontrado");
    }

    private async Task<List<Resultado>> BuscarAsync(string procura, CancellationToken cancelado)
    {
        string pagina = await BaixarAsync(new Uri("https://html.duckduckgo.com/html/?kl=br-pt&q=" + Uri.EscapeDataString(procura)), null, cancelado);
        var achados = new List<Resultado>();
        foreach (Match achado in Achado().Matches(pagina))
        {
            // O endereço vem dentro do link do buscador; os anúncios não têm esse formato
            string link = WebUtility.HtmlDecode(achado.Groups[1].Value);
            if (link.Split("uddg=") is not [_, var destino])
                continue;
            link = Uri.UnescapeDataString(destino.Split('&')[0]);
            if (link.Contains("duckduckgo.com/y.js") || achados.Any(a => a.Link == link))
                continue;
            achados.Add(new(Limpo(achado.Groups[2].Value), link, Limpo(Resumo().Match(achado.Groups[3].Value).Groups[1].Value)));
            if (achados.Count == Resultados)
                break;
        }
        return achados.Count == 0 && pagina.Contains("anomaly") ? throw new HttpRequestException("o buscador recusou por excesso de pedidos; tente daqui a pouco") : achados;
    }

    // Com a lista de sites, uma página que leva a outro site também é recusada
    private async Task<ResultadoDaAcao> AbrirAsync(string link, IReadOnlyCollection<string>? sites, int letras, CancellationToken cancelado)
    {
        var endereco = new Uri(link);
        if (endereco.Scheme is not ("https" or "http"))
            return new(false, "só páginas da internet");
        string pagina = await BaixarAsync(endereco, sites, cancelado), titulo = Limpo(Titulo().Match(pagina).Groups[1].Value);
        // A parte principal, quando a página diz qual é: sem os menus em volta
        string corpo = Principal().Match(pagina) is { Success: true } principal ? principal.Value : pagina;
        string texto = Marca().Replace(QuebraDeLinha().Replace(ForaDoTexto().Replace(corpo, " "), "\n"), "");     // na página inteira: uma marca pode ocupar várias linhas
        texto = string.Join('\n', texto.Split('\n').Select(Limpo).Where(l => l != ""));
        return texto == "" ? new(false, "a página não tem texto para ler") : new(true, $"{titulo}\n\n{(texto.Length > letras ? texto[..letras] + "\n(cortado)" : texto)}");
    }

    private static string Limpo(string html) => string.Join(' ', WebUtility.HtmlDecode(Marca().Replace(html, "")).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private async Task<string> BaixarAsync(Uri endereco, IReadOnlyCollection<string>? sites, CancellationToken cancelado)
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Get, endereco);
        return await EnviarAsync(pedido, sites, cancelado);
    }

    private async Task<string> EnviarAsync(HttpRequestMessage pedido, IReadOnlyCollection<string>? sites, CancellationToken cancelado)
    {
        using var resposta = await _http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelado);
        resposta.EnsureSuccessStatusCode();
        if (sites != null && !SitesConfiaveis.Confia(resposta.RequestMessage!.RequestUri!, sites))
            throw new HttpRequestException("a página levou a um site fora da lista");
        if (resposta.Content.Headers.ContentType?.MediaType is { } tipo && !tipo.StartsWith("text/") && !tipo.Contains("html") && !tipo.Contains("json"))
            throw new NotSupportedException("não é uma página de texto");
        await using var chegando = await resposta.Content.ReadAsStreamAsync(cancelado);
        var dados = new byte[MaximoDaPagina];
        int lidos = await chegando.ReadAtLeastAsync(dados, dados.Length, throwOnEndOfStream: false, cancelado);
        bool latino = resposta.Content.Headers.ContentType?.CharSet?.Trim('"').StartsWith("iso-8859", StringComparison.OrdinalIgnoreCase) == true;
        return (latino ? Encoding.Latin1 : Encoding.UTF8).GetString(dados, 0, lidos);
    }

    // Só endereços públicos: uma página não pode levar o programa ao roteador, a este computador ou à rede da casa
    private static async ValueTask<Stream> ConectarAsync(SocketsHttpConnectionContext contexto, CancellationToken cancelado)
    {
        var destino = contexto.DnsEndPoint;
        var publico = (await Dns.GetHostAddressesAsync(destino.Host, cancelado)).Where(Publico).ToArray();
        if (publico.Length == 0)
            throw new HttpRequestException("o endereço não é da internet");
        var ligacao = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await ligacao.ConnectAsync(publico, destino.Port, cancelado);
            return new NetworkStream(ligacao, ownsSocket: true);
        }
        catch
        {
            ligacao.Dispose();
            throw;
        }
    }

    private static bool Publico(IPAddress endereco)
    {
        if (endereco.IsIPv4MappedToIPv6)
            endereco = endereco.MapToIPv4();
        byte[] b = endereco.GetAddressBytes();
        if (endereco.AddressFamily == AddressFamily.InterNetworkV6)
            return (b[0] & 0xE0) == 0x20 && !(b[0] == 0x20 && b[1] == 0x02) && !(b[0] == 0x20 && b[1] == 0x01 && b[2] == 0 && b[3] == 0);   // sem os que embrulham um IPv4
        return !(b[0] is 0 or 10 or 127 or >= 224 || b[0] == 100 && b[1] is >= 64 and < 128 || b[0] == 169 && b[1] == 254
            || b[0] == 172 && b[1] is >= 16 and < 32 || b[0] == 192 && b[1] is (168 or 0) || b[0] == 198 && b[1] is (18 or 19));
    }
}
