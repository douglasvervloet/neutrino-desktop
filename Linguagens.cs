using System.Text.RegularExpressions;
using System.Text.Json;

namespace DevJR;

/// <summary>Em que linguagem o projeto está e o comando de costume para conferi-lo.</summary>
public static partial class Linguagens
{
    private static readonly (string Nome, string[] Arquivos)[] PelosArquivos =
    [
        (".NET", ["*.sln", "*.slnx", "*.csproj", "*.vbproj", "*.fsproj"]), ("Rust", ["Cargo.toml"]), ("Go", ["go.mod"]), ("Java", ["pom.xml", "build.gradle", "build.gradle.kts"]),
        ("Dart", ["pubspec.yaml"]), ("Swift", ["Package.swift"]), ("PHP", ["composer.json"]), ("C++", ["CMakeLists.txt"]), ("TypeScript", ["tsconfig.json"]), ("JavaScript", ["package.json"]),
        ("Python", ["pyproject.toml", "requirements.txt", "*.py"]), ("Java", ["*.java"]), ("PHP", ["*.php"]), ("Ruby", ["Gemfile", "Rakefile", "*.rb"]), ("Go", ["*.go"]), ("C++", ["*.c", "*.cpp", "*.cc"]), ("JavaScript", ["*.js", "*.mjs"]),
        ("Kotlin", ["*.kt"]), ("Perl", ["*.pl"]), ("Lua", ["*.lua"]), ("R", ["*.R"]), ("ASP clássico", ["*.asp"]), ("PowerShell", ["*.ps1", "*.psm1"]), ("bash", ["*.sh"]), ("bat", ["*.bat", "*.cmd"]), ("SQL", ["*.sql"]),
    ];

    /// <summary>"Geral" quando não dá para saber.</summary>
    public static string Achar(string pasta) => OndeEsta(pasta).Nome;

    /// <summary>Vazio quando não há um comando de costume.</summary>
    public static string Comando(string pasta)
    {
        var (nome, onde) = OndeEsta(pasta);
        string comando = Para(nome, onde);
        return comando == "" || onde == pasta ? comando : $"cd \"{Path.GetFileName(onde)}\" && {comando}";
    }

    /// <summary>O primeiro programa do comando que não está instalado; vazio quando todos estão.</summary>
    public static string FaltaInstalar(string pasta, string comando)
    {
        string[] doSistema = ["cd", "call", "cl", "echo", "set", "export", "if", "for", "test", "rem", "type", "copy", "del", "exit", "@echo", ScriptsDoProjeto.Comando, ProjetoUnity.Comando];
        foreach (string parte in comando.Split(["&&", "||", ";", "|", "&"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string programa = parte.Split(' ')[0];
            // Com aspas, variável ou caminho, quem sabe é o próprio sistema
            if (programa.All(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '+' or '.') && !doSistema.Contains(programa.ToLowerInvariant()) && !Instalado(pasta, programa))
                return programa;
        }
        return "";
    }

    [GeneratedRegex(@"(?<= )\*(?<final>\.(?:c|cpp|cc|kt|java))(?= |$)")]
    private static partial Regex TodosOsArquivos();

    /// <summary>No Windows, quem troca *.cpp pelos nomes é o programa, e nem todo compilador sabe.</summary>
    public static string ComOsNomes(string pasta, string comando) => !OperatingSystem.IsWindows() ? comando : TodosOsArquivos().Replace(comando, m =>
        Directory.GetFiles(pasta, "*" + m.Groups["final"].Value).Select(a => Path.GetFileName(a)).Where(a => a.EndsWith(m.Groups["final"].Value, StringComparison.OrdinalIgnoreCase)).ToList() is { Count: > 0 } nomes && !nomes.Any(n => ProgramaDeConsole.NomeEstranho().IsMatch(n)) ? string.Join(' ', nomes.Select(n => $"\"{n}\"")) : m.Value);

    private static bool Instalado(string pasta, string programa) => Onde(pasta, programa) is not null;

    internal static string? Onde(string pasta, string programa)
    {
        // No Windows, o arquivo sem final ao lado do .cmd ou do .bat é o script do Linux
        string[] finais = OperatingSystem.IsWindows() ? [.. Path.HasExtension(programa) ? (string[])[""] : [], .. (Environment.GetEnvironmentVariable("PATHEXT") ?? ".EXE;.CMD;.BAT").Split(';')] : [""];
        var pastas = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim('"'));
        if (OperatingSystem.IsWindows())
            pastas = pastas.Prepend(pasta).Concat(Directory.EnumerateDirectories(pasta));      // o Windows também procura na pasta atual
        return pastas.SelectMany(p => finais.Select(f => Path.Combine(p, programa + f))).FirstOrDefault(File.Exists);
    }

    // Na própria pasta ou, se ela só tiver outras pastas, na primeira de dentro que for um projeto
    private static (string Nome, string Onde) OndeEsta(string pasta)
    {
        if (De(pasta) is { } nome)
            return (nome, pasta);
        var dentro = new DirectoryInfo(pasta).EnumerateDirectories().Where(d => d.LinkTarget is null && !d.Name.StartsWith('.') && !Projeto.Ignorada(d.Name)).OrderBy(d => d.Name);
        foreach (var uma in dentro.Take(20))
            if (De(uma.FullName) is { } achada)
                return (achada, uma.FullName);
        return ("Geral", pasta);
    }

    private static string? De(string pasta) => ProjetoUnity.Serve(pasta) ? ProjetoUnity.Nome : PelosArquivos.FirstOrDefault(l => l.Arquivos.Any(a => Tem(pasta, a))).Nome;

    private static bool Tem(string pasta, string padrao)
    {
        try
        {
            return Directory.EnumerateFiles(pasta, padrao).Any();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string Para(string nome, string pasta)
    {
        bool windows = OperatingSystem.IsWindows();
        string python = windows ? "python" : "python3";
        switch (nome)
        {
            case ".NET":
                return Directory.EnumerateFiles(pasta, "*Test*.csproj", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 3, IgnoreInaccessible = true }).Any() ? "dotnet test" : "dotnet build";
            case "Rust":
                return "cargo test";
            case "Go":
                return Tem(pasta, "go.mod") ? "go vet ./... && go test ./..." : "";
            case "Java":
                if (Tem(pasta, "pom.xml"))
                    return (!Tem(pasta, "mvnw") ? "mvn" : windows ? "mvnw.cmd" : "sh mvnw") + " -q -B test";
                if (Tem(pasta, "build.gradle*"))
                    return (!Tem(pasta, "gradlew") ? "gradle" : windows ? "gradlew.bat" : "sh gradlew") + " test --console=plain";
                return "javac -encoding UTF-8 -d bin *.java";
            case "Dart":
                return File.ReadAllText(Path.Combine(pasta, "pubspec.yaml")).Contains("sdk: flutter") ? "flutter analyze" : "dart analyze";
            case "Swift":
                return "swift build";
            case "C++":
                return Tem(pasta, "CMakeLists.txt") ? "cmake -S . -B obj/cmake && cmake --build obj/cmake" : Tem(pasta, "Makefile") ? "make"
                    : CompiladorDeC.Conferir(pasta, string.Join(' ', ((string[])["*.c", "*.cpp", "*.cc"]).Where(a => Tem(pasta, a))), soC: !Tem(pasta, "*.cpp") && !Tem(pasta, "*.cc"));
            case "TypeScript" or "JavaScript":
                return DoNode(pasta);
            case "Python":
                return Tem(pasta, "test_*.py") ? $"{python} -m unittest" : $"{python} -m compileall -q .";
            case "PHP":
                return SoAbrir(pasta, "*.php", "php -l");
            case "PowerShell" or "bash" or "bat":
                return ScriptsDoProjeto.Comando;
            case ProjetoUnity.Nome:
                return ProjetoUnity.Comando;
            case "Ruby":
                return Tem(pasta, "Rakefile") ? "rake test" : SoAbrir(pasta, "*.rb", "ruby -c");
            case "Perl":
                return SoAbrir(pasta, "*.pl", "perl -c");
            case "Lua":
                return SoAbrir(pasta, "*.lua", "luac -p");
            case "Kotlin":
                return "kotlinc *.kt -d bin/programa.jar";
            default:
                return "";
        }
    }

    // Estes só conferem um arquivo por vez. O nome vai para uma linha de comando: um estranho fica de fora
    private static string SoAbrir(string pasta, string quais, string comando) => string.Join(" && ", Directory.EnumerateFiles(pasta, quais).Select(a => Path.GetFileName(a)).Where(a => !ProgramaDeConsole.NomeEstranho().IsMatch(a)).Order().Take(20).Select(a => $"{comando} \"{a}\""));

    // O "npm test" que o npm cria sozinho só dá erro: vale o teste de verdade, depois a compilação
    private static string DoNode(string pasta)
    {
        if (Tem(pasta, "package.json"))
        {
            try
            {
                using var pacote = JsonDocument.Parse(File.ReadAllText(Path.Combine(pasta, "package.json")));
                string script(string qual) => pacote.RootElement.TryGetProperty("scripts", out var scripts) && scripts.TryGetProperty(qual, out var texto) ? texto.GetString() ?? "" : "";
                if (script("test") != "" && !script("test").Contains("no test specified"))
                    return "npm test";
                foreach (string qual in (string[])["typecheck", "build", "lint"])
                    if (script(qual) != "")
                        return $"npm run {qual}";
            }
            catch (Exception e) when (e is JsonException or IOException or InvalidOperationException)
            {
                // package.json estragado ou pela metade
            }
        }
        return Tem(pasta, "tsconfig.json") ? "npx --no-install tsc --noEmit" : "";
    }
}
