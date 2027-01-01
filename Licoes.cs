using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>
/// Uma regra curta tirada de um erro que foi consertado. O peso sobe quando o erro volta e quando a lição ajudou a consertá-lo;
/// desce quando ela foi mostrada e o erro continuou. Com 0 ela não é mais usada. A pessoa pode mudar tudo.
/// </summary>
public sealed class Licao
{
    public string Tipo { get; set; } = "";
    public string Texto { get; set; } = "";
    public int Peso { get; set; } = 1;

    /// <summary>O erro de onde veio, sem nada do projeto: é por ela que se sabe que o erro voltou.</summary>
    public string Chave { get; set; } = "";
}

/// <summary>A lição que já existe para um erro que acabou de aparecer.</summary>
public sealed record LicaoDoErro(string Chave, string Texto);

/// <summary>O que houve com as lições mostradas: as que consertaram o erro e as que não adiantaram.</summary>
public sealed record NotaDasLicoes(List<string> Ajudaram, List<string> Falharam);

/// <summary>Um erro que ainda não tem lição.</summary>
public sealed record ErroNovo(string Chave, string Linha);

/// <summary>
/// O caderno de lições. O modelo não muda com o uso; o que muda é o que ele lê: as lições de maior peso antes de começar
/// (poucas, porque muitas viram ruído) e, quando um erro conhecido aparece, a lição dele junto do erro.
/// O peso não cai com o tempo: um erro que não volta pode ser a lição funcionando.
/// </summary>
public static partial class Licoes
{
    private const int NoPedido = 6, NoCaderno = 60, PorPedido = 3, MenorTexto = 15, MaiorTexto = 220, MaiorPeso = 99;

    // Erros de digitação e de arquivo que ainda faltava: a lição seria óbvia e tiraria o lugar de uma útil
    private static readonly string[] SemLicao = ["CS0103", "CS0246", "CS1001", "CS1002", "CS1003", "CS1022", "CS1026", "CS1031", "CS1513", "CS1519", "CS1525"];

    [GeneratedRegex(@"error ?\[?(?<codigo>[A-Z]+\d+)\]?: (?<texto>.+)")]
    private static partial Regex DoCompilador();

    [GeneratedRegex(@"^(Unhandled exception\. )?(?<tipo>[\w.]*(Exception|Error)): (?<texto>.+)$", RegexOptions.Multiline)]
    private static partial Regex DoPrograma();

    [GeneratedRegex("não aparece, porque ficou fora da área|aparece cortado")]
    private static partial Regex DaTela();

    [GeneratedRegex("""["'“][^"'”]*["'”]|\d+""")]
    private static partial Regex NomesENumeros();

    [GeneratedRegex("""["'“](?<nome>[^"'”]+)["'”]""")]
    private static partial Regex Nomes();

    [GeneratedRegex(@"^(?<peso>\d{1,2})\s+(?<tipo>[^\s:]+):\s*(?<texto>.+)$")]
    private static partial Regex Linha();

    /// <summary>Os erros diferentes de um texto, com uma chave que se repete em outro projeto.</summary>
    public static List<ErroNovo> Erros(string texto)
    {
        List<ErroNovo> erros = [];
        foreach (Match m in DoCompilador().Matches(texto).Where(m => !SemLicao.Contains(m.Groups["codigo"].Value)))
            erros.Add(new($"{m.Groups["codigo"].Value} {string.Join(' ', Nomes().Matches(m.Groups["texto"].Value).Select(n => n.Groups["nome"].Value))}".Trim(), m.Value.Trim()));
        foreach (Match m in DoPrograma().Matches(texto))
            erros.Add(new($"{m.Groups["tipo"].Value} {NomesENumeros().Replace(m.Groups["texto"].Value, "").Trim()}", m.Value.Trim()));
        foreach (string linha in texto.Split('\n').Where(l => DaTela().IsMatch(l)))
            erros.Add(new("tela: " + DaTela().Match(linha).Value, linha.Trim()));
        return erros.DistinctBy(e => e.Chave).ToList();
    }

    /// <summary>Soma um ao peso de cada erro que já tem lição e devolve os que ainda não têm.</summary>
    public static List<ErroNovo> Aconteceu(List<Licao> caderno, string tipo, string texto)
    {
        List<ErroNovo> novos = [];
        foreach (var erro in Erros(texto))
        {
            if (caderno.Find(l => l.Tipo == tipo && l.Chave == erro.Chave) is not { } licao)
                novos.Add(erro);
            else if (licao.Peso > 0)        // com peso 0 a pessoa desligou a lição
                licao.Peso = Math.Min(licao.Peso + 1, MaiorPeso);
        }
        return novos.Take(PorPedido).ToList();
    }

    public static List<LicaoDoErro> DosErros(List<Licao> caderno, string tipo, string texto)
    {
        var chaves = Erros(texto).Select(e => e.Chave).ToHashSet();
        return caderno.Where(l => l.Tipo == tipo && l.Peso > 0 && chaves.Contains(l.Chave)).Select(l => new LicaoDoErro(l.Chave, l.Texto)).ToList();
    }

    public static void DarNota(List<Licao> caderno, string tipo, NotaDasLicoes nota)
    {
        foreach (var licao in caderno.Where(l => l.Tipo == tipo && l.Peso > 0))
            licao.Peso = Math.Clamp(licao.Peso + (nota.Ajudaram.Contains(licao.Chave) ? 1 : 0) - (nota.Falharam.Contains(licao.Chave) ? 1 : 0), 0, MaiorPeso);
    }

    public static bool Anotar(List<Licao> caderno, Licao nova)
    {
        nova.Texto = string.Join(' ', nova.Texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (nova.Tipo == "" || nova.Chave == "" || nova.Texto.Length is < MenorTexto or > MaiorTexto
            || caderno.Exists(l => l.Tipo == nova.Tipo && (l.Chave == nova.Chave || l.Texto.Equals(nova.Texto, StringComparison.OrdinalIgnoreCase))))
            return false;
        nova.Peso = 1;
        // Cheio: sai a mais leve e, entre iguais, a mais antiga
        if (caderno.Count >= NoCaderno)
            caderno.Remove(caderno.MinBy(l => l.Peso)!);
        caderno.Add(nova);
        return true;
    }

    /// <summary>As lições que vão ao modelo: as de maior peso e, entre iguais, as mais novas.</summary>
    public static string ParaOModelo(List<Licao> caderno, string tipo) =>
        string.Join('\n', Enumerable.Reverse(caderno).Where(l => l.Tipo == tipo && l.Peso > 0).OrderByDescending(l => l.Peso).Take(NoPedido).Select(l => "- " + l.Texto));

    /// <summary>Uma por linha, como a pessoa vê e edita: "3 .NET: a regra".</summary>
    public static string Mostrar(List<Licao> caderno) => string.Join('\n', caderno.OrderByDescending(l => l.Peso).Select(l => $"{l.Peso} {l.Tipo}: {l.Texto}"));

    /// <summary>Lê o que a pessoa editou. Devolve também a primeira linha fora do formato.</summary>
    public static (List<Licao> Caderno, string Errada) Ler(List<Licao> antes, string texto)
    {
        List<Licao> caderno = [];
        var mostradas = antes.OrderByDescending(l => l.Peso).ToList();
        string[] linhas = texto.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < linhas.Length; i++)
        {
            if (Linha().Match(linhas[i]) is not { Success: true } m)
                return (antes, linhas[i]);
            string regra = m.Groups["texto"].Value, tipo = m.Groups["tipo"].Value;
            // A lição corrigida continua ligada ao erro dela: pelo texto ou, se só o texto mudou, pelo lugar
            var mesma = antes.Find(l => l.Texto == regra) ?? (linhas.Length == mostradas.Count ? mostradas[i] : null);
            caderno.Add(new Licao { Peso = int.Parse(m.Groups["peso"].Value), Tipo = tipo, Texto = regra, Chave = mesma?.Chave ?? "" });
        }
        return (caderno, "");
    }
}
