using System.Text;
using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>O que interessa na saída de um comando que falhou: os erros, sem os avisos e sem repetir o mesmo erro em cada linha.</summary>
public static partial class SaidaDoComando
{
    private const int LugaresPorErro = 12, LetrasDaPesquisa = 120;

    // "Tela.cs(18,31): error CS0234: O nome 'Color' não existe [Tela.csproj]" ou "CSC : error CS5001: ..."
    [GeneratedRegex(@"^\s*(?<onde>.+?) ?: error (?<codigo>\w+): (?<mensagem>.+?)(?:\s\[[^\]]*\])?\s*$")]
    private static partial Regex ErroDoCompilador();

    [GeneratedRegex(@"\bwarning\b|\baviso [A-Z]+\d+", RegexOptions.IgnoreCase)]
    private static partial Regex Aviso();

    [GeneratedRegex("""["'‘’“”`](?<nome>[\w.<>]+)["'‘’“”`]""")]
    private static partial Regex EntreAspas();

    // "ModuleNotFoundError: No module named 'x'"
    [GeneratedRegex(@"^\s*(?<nome>[\w.]*(Error|Exception)): (?<mensagem>.+)$", RegexOptions.Multiline)]
    private static partial Regex ErroAoRodar();

    /// <summary>"linhaDe" devolve o código do lugar do erro, para o modelo consertar sem ter de abrir o arquivo.</summary>
    public static string Resumir(string saida, Func<string, string>? linhaDe = null)
    {
        string[] linhas = saida.Split('\n');
        var erros = linhas.Select(l => ErroDoCompilador().Match(l)).Where(e => e.Success).ToList();
        var outras = linhas.Where(l => !ErroDoCompilador().IsMatch(l) && !Aviso().IsMatch(l)).ToList();
        if (erros.Count == 0)
            return outras.Count > 0 ? string.Join('\n', outras) : saida;
        // O compilador repete todos os erros no fim: o Distinct conta cada um só uma vez
        var unicos = erros.Select(e => (Onde: e.Groups["onde"].Value.Trim(), Codigo: e.Groups["codigo"].Value, Mensagem: e.Groups["mensagem"].Value)).Distinct().ToList();
        var texto = new StringBuilder($"Erros: {unicos.Count}\n");
        foreach (var iguais in unicos.GroupBy(e => (e.Codigo, e.Mensagem)))
        {
            var lugares = iguais.Select(e => e.Onde).ToList();
            texto.Append($"{lugares[0]}: error {iguais.Key.Codigo}: {iguais.Key.Mensagem}\n");
            if (linhaDe?.Invoke(lugares[0]) is { Length: > 0 } codigo)
                texto.Append($"  > {codigo}\n");
            if (lugares.Count > 1)
                texto.Append($"  o mesmo erro em mais {lugares.Count - 1}: {string.Join(", ", lugares.Skip(1).Take(LugaresPorErro))}{(lugares.Count - 1 > LugaresPorErro ? "…" : "")}. Conserte todos de uma vez com trocar_em_todos\n");
        }
        return texto + string.Join('\n', outras);
    }

    /// <summary>O que pesquisar sobre o primeiro erro: o código e os nomes citados, sem os do projeto. Vazio quando não há o que procurar.</summary>
    public static string Pesquisa(string saida, Func<string, bool> doProjeto)
    {
        string Nomes(string mensagem) => string.Join(' ', EntreAspas().Matches(mensagem).Select(n => n.Groups["nome"].Value).Where(n => !doProjeto(n)).Distinct());
        string texto = "";
        if (saida.Split('\n').Select(l => ErroDoCompilador().Match(l)).FirstOrDefault(e => e.Success) is { } erro)
            texto = $"{erro.Groups["codigo"].Value} {Nomes(erro.Groups["mensagem"].Value)}";
        else if (ErroAoRodar().Matches(saida).LastOrDefault() is { } aoRodar)
            texto = $"{aoRodar.Groups["nome"].Value} {Nomes(aoRodar.Groups["mensagem"].Value)}";
        return texto.Length > LetrasDaPesquisa ? texto[..LetrasDaPesquisa] : texto.Trim();
    }
}
