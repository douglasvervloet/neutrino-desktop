using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace DevJR;

/// <summary>Monta, fora da pasta da pessoa, um programa que usa o código do projeto e roda o teste que o modelo escreveu.</summary>
public static partial class TesteDeUso
{
    [GeneratedRegex(@"\bstatic\s+(async\s+)?(void|int|Task(<int>)?)\s+Main\s*\(")]
    private static partial Regex Entrada();

    [GeneratedRegex(@"^[ \t]*using\s+(?<nome>[\w.]+)\s*;[^\n]*\n?", RegexOptions.Multiline)]
    private static partial Regex Using();

    // Não valem para o teste: o ícone e o nome são do programa, e um aviso não pode impedir de testar
    private static readonly string[] NaoCopiar = ["ApplicationIcon", "ApplicationManifest", "StartupObject", "AssemblyName", "TreatWarningsAsErrors", "GenerateDocumentationFile"];

    [GeneratedRegex(@"\b(System\.IO\.)?File\.Delete\s*\(")]
    private static partial Regex ApagarArquivo();

    // O SQLite guarda o arquivo aberto depois de a conexão fechar, e o teste que apaga o próprio banco no fim pareceria falhar
    private const string ApagarNoTeste = """
        internal static class ApagarNoTeste
        {
            public static void Arquivo(string caminho)
            {
                foreach (string conexao in new[] { "Microsoft.Data.Sqlite.SqliteConnection, Microsoft.Data.Sqlite", "System.Data.SQLite.SQLiteConnection, System.Data.SQLite" })
                    System.Type.GetType(conexao)?.GetMethod("ClearAllPools")?.Invoke(null, null);
                System.IO.File.Delete(caminho);
            }
        }
        """;

    /// <summary>Cria o projeto do teste na pasta dada: o mesmo .csproj, com os arquivos do projeto menos o que tem a entrada do programa.</summary>
    public static void Montar(string pasta, string csproj, IEnumerable<string> fontes, string codigo)
    {
        CriarProjeto(pasta, csproj, fontes.Where(f => !TemEntrada(f)).Append("Teste.cs").Append("ApagarNoTeste.cs"));
        File.WriteAllText(Path.Combine(pasta, "Teste.cs"), ApagarArquivo().Replace(SemUsingInventado(codigo, csproj, fontes), "ApagarNoTeste.Arquivo("));
        File.WriteAllText(Path.Combine(pasta, "ApagarNoTeste.cs"), ApagarNoTeste);
    }

    /// <summary>Os arquivos que o projeto lista, na ordem dele: em F# ela importa, e nada entra sozinho.</summary>
    public static List<string> NaOrdem(string projeto) => [.. XDocument.Load(projeto).Descendants().Where(e => e.Name.LocalName == "Compile").Select(e => (string?)e.Attribute("Include")).OfType<string>().Select(f => Path.GetFullPath(f.Replace('\\', Path.DirectorySeparatorChar), Path.GetDirectoryName(projeto)!))];

    /// <summary>O programa inteiro, como ele é.</summary>
    public static void MontarInteiro(string pasta, string csproj, IEnumerable<string> fontes) => CriarProjeto(pasta, csproj, fontes);

    /// <summary>O programa inteiro, mais o código que segue o roteiro nas telas dele.</summary>
    public static void MontarComRoteiro(string pasta, string csproj, IEnumerable<string> fontes, string passos)
    {
        CriarProjeto(pasta, csproj, fontes.Append("UsarTelas.cs"));
        File.WriteAllText(Path.Combine(pasta, "passos.txt"), passos);
        using var modelo = typeof(TesteDeUso).Assembly.GetManifestResourceStream("UsarTelas.cs")!;
        using var arquivo = File.Create(Path.Combine(pasta, "UsarTelas.cs"));
        modelo.CopyTo(arquivo);
    }

    private static void CriarProjeto(string pasta, string csproj, IEnumerable<string> arquivos)
    {
        string raiz = Path.GetDirectoryName(csproj)!;
        var projeto = XDocument.Load(csproj);
        var tudo = projeto.Root!;
        tudo.Descendants().Where(e => NaoCopiar.Contains(e.Name.LocalName) || e.Name.LocalName is "OutputType" or "EnableDefaultCompileItems" or "Compile").ToList().ForEach(e => e.Remove());
        foreach (var caminho in tudo.Descendants().Where(e => e.Name.LocalName == "ProjectReference").Select(e => e.Attribute("Include")).Concat(tudo.Descendants().Where(e => e.Name.LocalName == "Import").Select(e => e.Attribute("Project"))))
            caminho?.SetValue(Path.GetFullPath(caminho.Value, raiz));
        foreach (var dll in tudo.Descendants().Where(e => e.Name.LocalName == "HintPath"))
            dll.Value = Path.GetFullPath(dll.Value, raiz);
        var nome = tudo.Name.Namespace;
        tudo.Add(new XElement(nome + "PropertyGroup", new XElement(nome + "OutputType", "Exe"), new XElement(nome + "EnableDefaultCompileItems", "false")));
        tudo.Add(new XElement(nome + "ItemGroup", arquivos.Select(f => new XElement(nome + "Compile", new XAttribute("Include", f)))));

        Directory.CreateDirectory(pasta);
        projeto.Save(Path.Combine(pasta, "Teste" + Path.GetExtension(csproj)));
    }

    // O modelo costuma escrever "using NomeDoProjeto;" mesmo quando as classes não têm namespace, e o teste não compilaria
    private static string SemUsingInventado(string codigo, string csproj, IEnumerable<string> fontes)
    {
        string tudo = string.Join('\n', fontes.Select(File.ReadAllText));
        return Using().Replace(codigo, m =>
        {
            string nome = m.Groups["nome"].Value;
            bool doProjeto = nome == Path.GetFileNameWithoutExtension(csproj) || Regex.IsMatch(tudo, $@"\b(class|record|struct|interface|enum)\s+{Regex.Escape(nome)}\b");
            return doProjeto && !Regex.IsMatch(tudo, $@"\bnamespace\s+{Regex.Escape(nome)}\b") ? "" : m.Value;
        });
    }

    private static bool TemEntrada(string fonte) => Path.GetFileName(fonte).Equals("Program.cs", StringComparison.OrdinalIgnoreCase) || Entrada().IsMatch(File.ReadAllText(fonte));
}
