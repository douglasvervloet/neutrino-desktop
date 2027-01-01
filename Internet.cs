using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>A pesquisa na internet, só quando a pessoa a liga na conversa: procura pelo DuckDuckGo e lê páginas públicas como texto.</summary>
public sealed partial class Internet
{
    private const int Resultados = 6, LetrasDaPagina = 9000, MaximoDaPagina = 3 << 20;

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

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Marca();

    [GeneratedRegex("<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Titulo();

    public async Task<ResultadoDaAcao> FazerAsync(string nome, string valor, CancellationToken cancelado)
    {
        try
        {
            return nome == "pesquisar" ? await PesquisarAsync(valor, cancelado) : await AbrirAsync(valor, cancelado);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or UriFormatException or InvalidOperationException or NotSupportedException
            || e is TaskCanceledException && !cancelado.IsCancellationRequested)
        {
            return new(false, e is TaskCanceledException ? "a página demorou demais" : e.Message);
        }
    }

    private async Task<ResultadoDaAcao> PesquisarAsync(string procura, CancellationToken cancelado)
    {
        string pagina = await BaixarAsync(new Uri("https://html.duckduckgo.com/html/?kl=br-pt&q=" + Uri.EscapeDataString(procura)), cancelado);
        var texto = new StringBuilder();
        foreach (Match achado in Achado().Matches(pagina))
        {
            // O endereço vem dentro do link do buscador; os anúncios não têm esse formato
            string link = WebUtility.HtmlDecode(achado.Groups[1].Value);
            if (link.Split("uddg=") is not [_, var destino])
                continue;
            link = Uri.UnescapeDataString(destino.Split('&')[0]);
            if (link.Contains("duckduckgo.com/y.js") || texto.ToString().Contains(link + "\n"))
                continue;
            texto.Append(Limpo(achado.Groups[2].Value)).Append('\n').Append(link).Append('\n').Append(Limpo(Resumo().Match(achado.Groups[3].Value).Groups[1].Value)).Append("\n\n");
            if (texto.ToString().Split("\n\n").Length > Resultados)
                break;
        }
        return texto.Length > 0 ? new(true, texto.ToString().TrimEnd())
            : new(false, pagina.Contains("anomaly") ? "o buscador recusou por excesso de pedidos; tente daqui a pouco" : "nada encontrado");
    }

    private async Task<ResultadoDaAcao> AbrirAsync(string link, CancellationToken cancelado)
    {
        var endereco = new Uri(link);
        if (endereco.Scheme is not ("https" or "http"))
            return new(false, "só páginas da internet");
        string pagina = await BaixarAsync(endereco, cancelado), titulo = Limpo(Titulo().Match(pagina).Groups[1].Value);
        string texto = QuebraDeLinha().Replace(ForaDoTexto().Replace(pagina, " "), "\n");
        texto = string.Join('\n', texto.Split('\n').Select(Limpo).Where(l => l != ""));
        return texto == "" ? new(false, "a página não tem texto para ler") : new(true, $"{titulo}\n\n{(texto.Length > LetrasDaPagina ? texto[..LetrasDaPagina] + "\n(cortado)" : texto)}");
    }

    private static string Limpo(string html) => string.Join(' ', WebUtility.HtmlDecode(Marca().Replace(html, "")).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private async Task<string> BaixarAsync(Uri endereco, CancellationToken cancelado)
    {
        using var resposta = await _http.GetAsync(endereco, HttpCompletionOption.ResponseHeadersRead, cancelado);
        resposta.EnsureSuccessStatusCode();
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
