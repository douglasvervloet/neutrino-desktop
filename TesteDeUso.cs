using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace NeutrinoDesktop;

/// <summary>Monta, fora da pasta da pessoa, um programa que usa o código do projeto e roda o teste que o modelo escreveu.</summary>
public static partial class TesteDeUso
{
    [GeneratedRegex(@"\bstatic\s+(async\s+)?(void|int|Task(<int>)?)\s+Main\s*\(")]
    private static partial Regex Entrada();

    // Não valem para o teste: o ícone e o nome são do programa, e um aviso não pode impedir de testar
    private static readonly string[] NaoCopiar = ["ApplicationIcon", "ApplicationManifest", "StartupObject", "AssemblyName", "TreatWarningsAsErrors", "GenerateDocumentationFile"];

    /// <summary>Cria o projeto do teste na pasta dada: o mesmo .csproj, com os arquivos do projeto menos o que tem a entrada do programa.</summary>
    public static void Montar(string pasta, string csproj, IEnumerable<string> fontes, string codigo)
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
        tudo.Add(new XElement(nome + "ItemGroup", fontes.Where(f => !TemEntrada(f)).Append("Teste.cs").Select(f => new XElement(nome + "Compile", new XAttribute("Include", f)))));

        Directory.CreateDirectory(pasta);
        projeto.Save(Path.Combine(pasta, "Teste.csproj"));
        File.WriteAllText(Path.Combine(pasta, "Teste.cs"), codigo);
    }

    private static bool TemEntrada(string fonte) => Path.GetFileName(fonte).Equals("Program.cs", StringComparison.OrdinalIgnoreCase) || Entrada().IsMatch(File.ReadAllText(fonte));
}
