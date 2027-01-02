using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace DevJR;

/// <summary>Tira o texto de um documento do Word, do Excel ou do PowerPoint (.docx, .xlsx e .pptx), sem precisar do Office.</summary>
public static partial class LeitorDoOffice
{
    private const int MaiorLinha = 4000;
    // Um arquivo pequeno pode abrir enorme, ou com milhares de caixas uma dentro da outra, de propósito
    private const long MaiorParte = 32L << 20, MaiorDocumento = 150L << 20;
    private const int MaisFundo = 60;
    [ThreadStatic] private static long _aberto;      // quanto deste documento já foi aberto
    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main", X = "http://schemas.openxmlformats.org/spreadsheetml/2006/main",
        M = "http://schemas.openxmlformats.org/officeDocument/2006/math", A = "http://schemas.openxmlformats.org/drawingml/2006/main", P = "http://schemas.openxmlformats.org/presentationml/2006/main", R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static bool Serve(string nome) => Path.GetExtension(nome).ToLowerInvariant() is ".docx" or ".docm" or ".xlsx" or ".xlsm" or ".pptx" or ".pptm" or ".doc" or ".xls" or ".ppt";

    // O nome do estilo muda com o idioma do Word: Heading1, Ttulo1
    [GeneratedRegex(@"^(Heading|T.?tulo)(?<nivel>[1-6])$", RegexOptions.IgnoreCase)]
    private static partial Regex Titulo();

    // O que não é data num formato: textos, cores e moedas. [h] e [mm] são horas que passam de 24
    [GeneratedRegex("\"[^\"]*\"|\\\\.|\\[(?!(?:h+|m+|s+)\\])[^\\]]*\\]|_.|\\*.|\\b(?!(?:[dmyhs]+)\\b)[A-Za-z]{2,}\\b", RegexOptions.IgnoreCase)]
    private static partial Regex TextoDoFormato();

    [GeneratedRegex("yy|d|h|m{1,2}:s|\\[(?:m+|s+)\\]", RegexOptions.IgnoreCase)]
    private static partial Regex PedacoDeData();

    [GeneratedRegex(@"\[(h+|m+|s+)\]", RegexOptions.IgnoreCase)]
    private static partial Regex HorasCorridas();

    /// <summary>O texto que cabe em tantas letras; se sobrar, o fim diz que foi cortado.</summary>
    public static ResultadoDaAcao Ler(byte[] dados, int letras)
    {
        // O formato antigo e o que tem senha começam igual
        if (dados.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xD0, 0xCF, 0x11, 0xE0]))
            return new(false, "o documento tem senha ou é do formato antigo do Office. Salve como .docx, .xlsx ou .pptx, sem senha.");
        _aberto = 0;
        try
        {
            using var pacote = new ZipArchive(new MemoryStream(dados));
            var linhas = pacote.GetEntry("word/document.xml") is not null ? DoWord(pacote) : pacote.GetEntry("xl/workbook.xml") is not null ? DoExcel(pacote) : DoPowerPoint(pacote);
            var texto = new StringBuilder();
            bool cortou = false;
            foreach (string linha in linhas.SelectMany(Partida))
            {
                if (cortou = texto.Length + linha.Length + 60 > letras)
                    break;
                texto.Append(linha).Append('\n');
            }
            return texto.Length == 0 && cortou ? new(false, "não cabe na conversa.")
                : texto.ToString().Trim() is not { Length: > 0 } tudo ? new(false, "o documento não tem texto para ler.")
                : new(true, cortou ? $"{tudo}\n(só o começo: o resto não coube)" : tudo);
        }
        catch (Exception e) when (e is IOException or NotSupportedException or InvalidDataException or XmlException or FormatException or NullReferenceException or ArgumentException or OverflowException or KeyNotFoundException or IndexOutOfRangeException or InvalidOperationException)
        {
            return new(false, e.Message == GrandeDemais ? GrandeDemais : "o documento não abriu (pode estar estragado).");
        }
    }

    // Uma planilha larga vira uma linha de milhares de letras, que não se lê por pedaços
    private static IEnumerable<string> Partida(string linha)
    {
        while (linha.Length > MaiorLinha)
        {
            int onde = linha.LastIndexOf(' ', MaiorLinha) is > 0 and var espaco ? espaco : MaiorLinha;
            yield return linha[..onde];
            linha = linha[onde..].TrimStart();
        }
        yield return linha;
    }

    private const string GrandeDemais = "o documento é grande demais para ler.";

    private static XElement? Parte(ZipArchive pacote, string nome)
    {
        nome = nome.TrimStart('/');
        if ((pacote.GetEntry(nome) ?? pacote.Entries.FirstOrDefault(e => e.FullName.Equals(nome, StringComparison.OrdinalIgnoreCase))) is not { } parte)
            return null;
        if (parte.Length > MaiorParte || (_aberto += parte.Length + 1024) > MaiorDocumento)
            throw new InvalidDataException(GrandeDemais);
        using var aberta = XmlReader.Create(parte.Open(), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = true, MaxCharactersInDocument = MaiorParte });
        var tudo = XElement.Load(aberta);
        // O "Strict Open XML" tem outros endereços para os mesmos nomes
        if (tudo.Name.NamespaceName.StartsWith(Estrito))
            foreach (var e in tudo.DescendantsAndSelf())
            {
                e.Name = Comum(e.Name);
                e.ReplaceAttributes(e.Attributes().Where(a => !a.IsNamespaceDeclaration).Select(a => new XAttribute(Comum(a.Name), a.Value)).ToList());
            }
        return tudo;
    }

    private const string Estrito = "http://purl.oclc.org/ooxml/";

    private static XName Comum(XName nome) => nome.NamespaceName is var onde && onde.StartsWith(Estrito)
        ? XName.Get(nome.LocalName, "http://schemas.openxmlformats.org/" + (onde[Estrito.Length..].Split('/') is [var qual, .. var resto] ? $"{qual}/2006/{string.Join('/', resto)}" : "")) : nome;

    // Cada parte diz, num arquivo ao lado, onde estão as que ela usa
    private static Dictionary<string, string> Ligacoes(ZipArchive pacote, string pasta, string nome) =>
        Parte(pacote, $"{pasta}/_rels/{nome}.rels")?.Elements().ToDictionary(l => (string)l.Attribute("Id")!, l => (string?)l.Attribute("TargetMode") == "External" ? "" : new Uri(new Uri($"http://pacote/{pasta}/"), (string)l.Attribute("Target")!).AbsolutePath.TrimStart('/') is var onde ? Uri.UnescapeDataString(onde) : "") ?? [];

    private static IEnumerable<string> DoWord(ZipArchive pacote)
    {
        foreach (string linha in Blocos(Parte(pacote, "word/document.xml")!.Element(W + "body")!))
            yield return linha;
        foreach (var (comeco, titulo) in ((string, string)[])[("header", "Cabeçalho"), ("footer", "Rodapé"), ("footnotes", "Notas de rodapé"), ("endnotes", "Notas do fim"), ("comments.", "Comentários")])
        {
            var textos = pacote.Entries.Where(e => e.FullName.StartsWith("word/" + comeco, StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".xml")).ToList()
                .SelectMany(e => Parte(pacote, e.FullName)!.DescendantsAndSelf().Where(x => x.Element(W + "p") is not null && !x.Ancestors(W + "tbl").Any()).SelectMany(x => Blocos(x))).Where(t => t.Trim() != "").Distinct().ToList();
            if (textos.Count > 0)
                yield return $"[{titulo}]\n{string.Join('\n', textos)}";
        }
    }

    private static IEnumerable<string> Blocos(XElement dentro) => Blocos(dentro, 0);

    private static IEnumerable<string> Blocos(XElement dentro, int fundo)
    {
        if (fundo > MaisFundo)
            throw new InvalidDataException();
        foreach (var e in dentro.Elements())
        {
            if (e.Name == W + "p")
                yield return Paragrafo(e);
            else if (e.Name == W + "tbl")
            {
                foreach (var linha in e.Descendants(W + "tr").Where(l => l.Ancestors(W + "tbl").First() == e))
                    yield return "| " + string.Join(" | ", linha.Descendants(W + "tc").Where(c => c.Ancestors(W + "tr").First() == linha).Select(c => string.Join(' ', Blocos(c, fundo + 1).Where(t => t != "")))) + " |";
                yield return "";
            }
            else if (e.Name == W + "customXml" || e.Name == W + "ins")
                foreach (string linha in Blocos(e, fundo + 1))
                    yield return linha;
            else if (e.Name == W + "sdt" && e.Element(W + "sdtContent") is { } controle)
                foreach (string linha in Blocos(controle, fundo + 1))
                    yield return linha;
        }
    }

    private static string Paragrafo(XElement p)
    {
        var texto = new StringBuilder();
        // O texto apagado com controle de alterações fica em w:delText, e não entra. O mesmo desenho vem duas vezes: vale a primeira
        foreach (var e in p.Descendants().Where(e => !e.Ancestors().Any(a => a.Name.LocalName is "Fallback" or "pPr")))
            if (e.Name == W + "t" || e.Name == M + "t")
                texto.Append(e.Value);
            else if (e.Name == W + "noBreakHyphen")
                texto.Append('-');
            else if (e.Name == W + "p" && texto.Length > 0)
                texto.Append('\n');      // de uma caixa de texto dentro do parágrafo
            else if (e.Name == W + "tab")
                texto.Append('\t');
            else if (e.Name == W + "br" || e.Name == W + "cr")
                texto.Append('\n');
        var estilo = p.Element(W + "pPr");
        var titulo = Titulo().Match((string?)estilo?.Element(W + "pStyle")?.Attribute(W + "val") ?? "");
        string antes = texto.Length == 0 ? "" : titulo.Success ? new string('#', int.Parse(titulo.Groups["nivel"].Value)) + " " : estilo?.Element(W + "numPr") is not null ? "- " : "";
        return antes + texto;
    }

    private static IEnumerable<string> DoExcel(ZipArchive pacote)
    {
        var livro = Parte(pacote, "xl/workbook.xml")!;
        var onde = Ligacoes(pacote, "xl", "workbook.xml");
        string[] textos = [.. Parte(pacote, "xl/sharedStrings.xml")?.Elements(X + "si").Select(TextoDe) ?? []];
        var estilos = Parte(pacote, "xl/styles.xml");
        var formatos = estilos?.Element(X + "numFmts")?.Elements().ToDictionary(f => (int)f.Attribute("numFmtId")!, f => (string)f.Attribute("formatCode")!) ?? [];
        string[] datas = [.. estilos?.Element(X + "cellXfs")?.Elements().Select(f => DeData((int?)f.Attribute("numFmtId") ?? 0, formatos)) ?? []];
        bool de1904 = (string?)livro.Element(X + "workbookPr")?.Attribute("date1904") is "1" or "true";
        foreach (var folha in livro.Element(X + "sheets")!.Elements())
        {
            var formulas = new Dictionary<string, string>();
            if (Parte(pacote, onde[(string)folha.Attribute(R + "id")!]) is not { } planilha || planilha.Element(X + "sheetData") is not { } tudo)
                continue;
            yield return $"[Planilha {(string?)folha.Attribute("name")}{((string?)folha.Attribute("state") is "hidden" or "veryHidden" ? ", oculta" : "")}]";
            foreach (var linha in tudo.Elements(X + "row"))
            {
                var celulas = linha.Elements(X + "c").Select(c => (Onde: (string?)c.Attribute("r"), Texto: Celula(c, formulas))).Where(c => c.Texto != "").ToList();
                if (celulas.Count > 0)
                    yield return string.Join(" | ", celulas.Select(c => $"{c.Onde}: {c.Texto}"));
            }
            yield return "";
        }

        string Celula(XElement c, Dictionary<string, string> divididas)
        {
            string tipo = (string?)c.Attribute("t") ?? "n", valor = c.Element(X + "v")?.Value ?? "";
            if (tipo == "s" && valor != "")
                valor = textos[int.Parse(valor)];
            else if (tipo == "inlineStr")
                valor = c.Element(X + "is") is { } dentro ? TextoDe(dentro) : "";
            else if (tipo == "b" && valor != "")
                valor = valor == "1" ? "VERDADEIRO" : "FALSO";
            else if (tipo == "n" && double.TryParse(valor, CultureInfo.InvariantCulture, out double numero))
                valor = (int?)c.Attribute("s") is { } estilo && estilo < datas.Length && datas[estilo] is not "" and var formato ? Data(numero, de1904, formato) : numero.ToString("0.###############", CultureInfo.InvariantCulture);
            // A mesma fórmula em várias células só vem escrita na primeira
            var f = c.Element(X + "f");
            string formula = f?.Value ?? "", grupo = (string?)f?.Attribute("si") ?? "";
            if (grupo != "" && formula != "")
                divididas[grupo] = $"{(string?)c.Attribute("r")}: {formula}";
            else if (grupo != "" && divididas.TryGetValue(grupo, out string? primeira))
                formula = $"como em {primeira}";
            return formula == "" ? valor : $"{valor} (={formula})".TrimStart();
        }
    }

    // A pronúncia, que o japonês guarda junto, não é texto
    private static string TextoDe(XElement e) => string.Concat(e.Descendants(X + "t").Where(t => t.Parent!.Name != X + "rPh").Select(t => t.Value)).Replace('\n', ' ');

    // Para o Excel, data é um número com formato de data. Devolve o formato, ou vazio quando não é
    private static string DeData(int qual, Dictionary<int, string> formatos) => qual == 46 ? "[h]" : qual is >= 14 and <= 22 or 45 or 47 ? "data"
        : formatos.TryGetValue(qual, out string? formato) && TextoDoFormato().Replace(formato, "") is var resto && PedacoDeData().IsMatch(resto) ? resto : "";

    private static string Data(double numero, bool de1904, string formato)
    {
        if (numero is < 0 or > 2958465)
            return numero.ToString(CultureInfo.InvariantCulture);
        if (HorasCorridas().IsMatch(formato))
            return TimeSpan.FromDays(numero) is var tempo ? $"{(long)tempo.TotalHours}:{tempo:mm\\:ss}" : "";
        if (numero < 1 && !(de1904 && numero == 0))
            return DateTime.FromOADate(numero).ToString("HH:mm:ss");
        // O Excel conta um 29/02/1900 que não existiu
        var data = DateTime.FromOADate(de1904 ? numero + 1462 : numero < 60 ? numero + 1 : numero);
        return data.ToString(data.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss");
    }

    private static IEnumerable<string> DoPowerPoint(ZipArchive pacote)
    {
        var ordem = Parte(pacote, "ppt/presentation.xml") ?? throw new InvalidDataException();
        var onde = Ligacoes(pacote, "ppt", "presentation.xml");
        int numero = 0;
        foreach (var um in ordem.Element(P + "sldIdLst")?.Elements() ?? [])
        {
            string caminho = onde[(string)um.Attribute(R + "id")!].TrimStart('/');
            yield return $"[Slide {++numero}]";
            foreach (string linha in Textos(Parte(pacote, caminho)))
                yield return linha;
            var usa = Ligacoes(pacote, "ppt/slides", Path.GetFileName(caminho)).Values.ToList();
            // O SmartArt fica numa parte separada
            foreach (string linha in usa.Where(l => l.Contains("/diagrams/data")).SelectMany(l => Textos(Parte(pacote, l))))
                yield return linha;
            if (usa.Find(l => l.Contains("notesSlide")) is { } notas && Textos(Parte(pacote, notas)).ToList() is { Count: > 0 } escritas)
                yield return "Notas: " + string.Join(' ', escritas);
            yield return "";
        }
    }

    // Sem o número do slide, que é um campo
    private static IEnumerable<string> Textos(XElement? slide)
    {
        foreach (var e in slide?.Descendants().Where(e => e.Name == A + "p" && !e.Ancestors(A + "tbl").Any() || e.Name == A + "tr") ?? [])
        {
            string texto = e.Name == A + "tr" ? "| " + string.Join(" | ", e.Elements(A + "tc").Select(Corrido)) + " |" : Corrido(e);
            if (texto.Trim() != "")
                yield return texto;
        }
        static string Corrido(XElement e) => string.Concat(e.Descendants().Where(t => t.Name == A + "t" && (string?)t.Parent!.Attribute("type") != "slidenum" || t.Name == A + "br" || t.Name == A + "p" && t.ElementsBeforeSelf(A + "p").Any()).Select(t => t.Name == A + "t" ? t.Value : " "));
    }
}
