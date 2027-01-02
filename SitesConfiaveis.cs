namespace JuniorN;

/// <summary>Os sites em que o aplicativo pode pesquisar um erro com uma pasta aberta. A lista é da pessoa; cada um vale também para os endereços dentro dele.</summary>
public static class SitesConfiaveis
{
    /// <summary>Só documentação oficial: nos sites abertos a qualquer um (fóruns, GitHub), uma página pode trazer código mal-intencionado.</summary>
    public static List<string> Padrao() => ["learn.microsoft.com", "docs.python.org", "developer.mozilla.org", "nodejs.org", "docs.avaloniaui.net", "sqlite.org", "postgresql.org", "docs.oracle.com", "react.dev", "vite.dev", "gnu.org"];

    /// <summary>Um site por linha, aceitando o endereço inteiro colado do navegador. Devolve também a primeira linha que não é um site.</summary>
    public static (List<string> Sites, string Errada) Ler(string texto)
    {
        var sites = new List<string>();
        foreach (string linha in texto.Split(['\n', ',', ' '], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Uri.TryCreate(linha.Contains("://") ? linha : "https://" + linha, UriKind.Absolute, out var endereco)
                || endereco.HostNameType != UriHostNameType.Dns || !endereco.IdnHost.Trim('.').Contains('.'))
                return (sites, linha);
            string site = endereco.IdnHost.Trim('.').ToLowerInvariant();
            site = site.StartsWith("www.") ? site[4..] : site;
            if (!sites.Contains(site))
                sites.Add(site);
        }
        return (sites, "");
    }

    public static bool Confia(Uri endereco, IReadOnlyCollection<string> sites) =>
        endereco.Scheme == "https" && !ForumDaMicrosoft(endereco) && sites.Any(s => endereco.IdnHost.Equals(s, StringComparison.OrdinalIgnoreCase) || endereco.IdnHost.EndsWith("." + s, StringComparison.OrdinalIgnoreCase));

    // Dentro do site da documentação, em /answers/, qualquer pessoa escreve
    private static bool ForumDaMicrosoft(Uri endereco) =>
        endereco.IdnHost.Equals("learn.microsoft.com", StringComparison.OrdinalIgnoreCase) && endereco.AbsolutePath.Contains("/answers/", StringComparison.OrdinalIgnoreCase);
}
