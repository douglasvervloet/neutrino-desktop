using System.Text.Json;
using System.Text.RegularExpressions;

namespace DevJR;

/// <summary>Descobre como rodar o programa de console de um projeto que não é .NET: o que montar antes e o que abrir.</summary>
public static partial class ProgramaDeConsole
{
    private const int MaiorFonte = 1 << 20;
    private static readonly string Exe = OperatingSystem.IsWindows() ? ".exe" : "";

    /// <summary>"Montar" é o comando que roda uma vez, na cópia; vazio quando não precisa. "Programa" pode ser um arquivo que a montagem cria na cópia, ou um script, que só roda isolado.</summary>
    public sealed record Jeito(string Montar, string Programa, params string[] Antes)
    {
        /// <summary>Os que só rodam isolados; vazio quando o programa não é um script.</summary>
        public List<string> Scripts { get; init; } = [];
        public bool Isolado => Scripts.Count > 0;
    }

    // O arquivo por onde cada linguagem começa: os finais, os nomes de costume e a marca de quem é chamado pela linha de comando
    [GeneratedRegex(@"^if\s+__name__\s*==|^main\(|^print\(|\binput\(|\bsys\.argv\b", RegexOptions.Multiline)]
    private static partial Regex ComecoEmPython();

    [GeneratedRegex(@"\bprocess\.(argv|stdin)|\brequire\.main\b|\breadline\b|^console\.log\(|^main\(", RegexOptions.Multiline)]
    private static partial Regex ComecoEmNode();

    [GeneratedRegex(@"\$0|\$PROGRAM_NAME|\bARGV\b|\bgets\b|\$stdin\b|\bSTDIN\b|^puts\b", RegexOptions.Multiline)]
    private static partial Regex ComecoEmRuby();

    [GeneratedRegex(@"\$argv\b|\bSTDIN\b|php://stdin|\bPHP_SAPI\b|\breadline\s*\(|\bgetopt\s*\(")]
    private static partial Regex ComecoEmPhp();

    [GeneratedRegex(@"@ARGV|\$ARGV\b|<STDIN>|<>|^\s*(print|say|printf)\b", RegexOptions.Multiline)]
    private static partial Regex ComecoEmPerl();

    [GeneratedRegex(@"\barg\s*\[|\bio\.(read|write|stdin|lines)\b|^print\s*\(", RegexOptions.Multiline)]
    private static partial Regex ComecoEmLua();

    [GeneratedRegex(@"\bcommandArgs\s*\(|\bfile\(\s*[""']stdin|^(cat|print)\s*\(", RegexOptions.Multiline)]
    private static partial Regex ComecoEmR();

    [GeneratedRegex(@"^\s*fun\s+main\s*\(", RegexOptions.Multiline)]
    private static partial Regex ComecoEmKotlin();

    [GeneratedRegex(@"^\s*func\s+main\s*\(\s*\)", RegexOptions.Multiline)]
    private static partial Regex ComecoEmGo();

    [GeneratedRegex(@"\bstatic\s+(final\s+)?void\s+main\s*\(")]
    private static partial Regex ComecoEmJava();

    [GeneratedRegex(@"^\s*package\s+(?<nome>[\w.]+)\s*;", RegexOptions.Multiline)]
    private static partial Regex Pacote();

    [GeneratedRegex(@"\bmain\s*\(")]
    private static partial Regex ComecoEmC();

    [GeneratedRegex(@"^\s*node\s+(?<arquivo>[^\s-]\S*)")]
    private static partial Regex ScriptDoNode();

    [GeneratedRegex(@"^\[(?:package|\[bin\])\](?:\s*\n(?!\[).*)*?\s*\n\s*name\s*=\s*[""'](?<nome>[\w-]+)[""']", RegexOptions.Multiline)]
    private static partial Regex NomeNoCargo();

    // Os nomes vão para uma linha de comando: um "$(...)" ou um "%...%" no nome seria executado
    [GeneratedRegex(@"^-|[^\w .()+/\\-]")]
    internal static partial Regex NomeEstranho();

    // Com janela ou servidor, o programa ficaria esperando alguém
    [GeneratedRegex(@"\b(tkinter|PyQt\d|PySide\d|pygame|kivy|wxPython|streamlit|javax\.swing|java\.awt|javafx|electron|createServer|document\.(getElementById|querySelector|createElement)|ListenAndServe|HttpListener)\b|\bFlask\s*\(|\bFastAPI\s*\(|\bexpress\s*\(|\.listen\s*\(")]
    private static partial Regex ComJanelaOuServidor();

    /// <summary>Nulo quando o projeto não tem um programa de console que dê para reconhecer, ou falta instalar o que o roda.</summary>
    public static Jeito? Achar(string raiz, IEnumerable<FileInfo> arquivos)
    {
        if (Linguagens.Achar(raiz) is "PowerShell" or "bash" or "bat")
            return ScriptIsolado.Achar(raiz, arquivos) is [var script, ..] scripts ? new("", script) { Scripts = scripts } : null;
        if (Reconhecer(raiz, arquivos) is not { } jeito || jeito.Montar.Contains('"') && arquivos.Any(a => a.Extension is ".java" or ".kt" or ".go" or ".c" or ".cc" or ".cpp" && (NomeEstranho().IsMatch(Path.GetRelativePath(raiz, a.FullName)) || !OperatingSystem.IsWindows() && a.FullName.Contains('\\'))))
            return null;
        string precisa = jeito.Montar == "" ? jeito.Programa : jeito.Montar.Split(' ')[0];
        return precisa == "call" || File.Exists(precisa) || Linguagens.Onde(raiz, precisa) is not null ? jeito : null;
    }

    /// <summary>O que impede de rodar, dito de um jeito que dê para consertar.</summary>
    public static string PorQueNao(string raiz, IEnumerable<FileInfo> arquivos)
    {
        var todos = arquivos.ToList();
        if (todos.Find(a => a.Extension.EndsWith("proj", StringComparison.OrdinalIgnoreCase) && a.Extension.ToLowerInvariant() is not (".csproj" or ".vbproj" or ".fsproj" or ".vcxproj" or ".proj")) is { } torto)
            return $"{torto.Name} tem o final errado: é .csproj em C#, .vbproj em VB .NET e .fsproj em F#. Crie com o nome certo e apague este";
        var comecos = todos.Where(a => a.Length < MaiorFonte && !DeTeste(a.Name) && (a.Extension is ".c" or ".cpp" or ".cc" && ComecoEmC().IsMatch(Ler(a)) || a.Extension == ".kt" && ComecoEmKotlin().IsMatch(Ler(a)))).ToList();
        if (comecos.Count > 1)
            return $"há mais de um main ({string.Join(", ", comecos.Select(a => a.Name))}), e o programa só pode ter um: apague o que sobra";
        if (Reconhecer(raiz, todos) is { } jeito && (jeito.Montar == "" ? jeito.Programa : jeito.Montar.Split(' ')[0]) is var precisa && precisa != "call" && !File.Exists(precisa) && Linguagens.Onde(raiz, precisa) is null)
            return $"falta instalar: {precisa}. Não dá para rodar aqui; confira a lógica relendo o código e diga isso à pessoa";
        return "não achei um programa de console para rodar: só serve para os que começam num arquivo da pasta do projeto e escrevem no terminal";
    }

    private static Jeito? Reconhecer(string raiz, IEnumerable<FileInfo> arquivos)
    {
        string pacote = Path.Combine(raiz, "package.json");
        if (File.Exists(pacote) && PaginaDoProjeto.PrecisaMontar().IsMatch(File.ReadAllText(pacote)))
            return null;
        var fontes = arquivos.Where(a => a.Length < MaiorFonte).ToList();
        string linguagem = Linguagens.Achar(raiz);
        switch (linguagem)
        {
            case "Python":
                return Comeco(raiz, fontes, [".py"], ["main.py", "__main__.py", "app.py"], ComecoEmPython()) is { } python ? new("", PaginaDoProjeto.Python(raiz), python) : null;
            case "JavaScript" or "TypeScript":
                return (DoPacote(raiz, fontes) ?? (linguagem == "TypeScript" ? null : Comeco(raiz, fontes, [".js", ".mjs", ".cjs"], ["index.js", "main.js", "app.js", "cli.js"], ComecoEmNode()))) is { } node ? new("", "node", node) : null;
            case "Ruby":
                return Comeco(raiz, fontes, [".rb"], ["main.rb", "app.rb"], ComecoEmRuby()) is { } ruby ? new("", "ruby", ruby) : null;
            case "PHP":
                return Comeco(raiz, fontes, [".php"], ["main.php", "index.php", "cli.php", "app.php"], ComecoEmPhp()) is { } php ? new("", "php", php) : null;
            case "Perl":
                return Comeco(raiz, fontes, [".pl"], ["main.pl", "app.pl"], ComecoEmPerl()) is { } perl ? new("", "perl", perl) : null;
            case "Lua":
                return Comeco(raiz, fontes, [".lua"], ["main.lua", "app.lua", "init.lua"], ComecoEmLua()) is { } lua ? new("", "lua", lua) : null;
            case "R":
                return Comeco(raiz, fontes, [".R", ".r"], ["main.R", "app.R"], ComecoEmR()) is { } r ? new("", "Rscript", r) : null;
            case "Kotlin":
                var kotlin = fontes.Where(a => a.Extension == ".kt" && !DeTeste(a.Name)).ToList();
                return kotlin.Count(a => ComecoEmKotlin().IsMatch(Ler(a))) == 1 && !TemTela(kotlin, [".kt"])
                    ? new($"kotlinc {Nomes(raiz, kotlin)} -include-runtime -d programa.jar", "java", "-Dstdout.encoding=UTF-8", "-Dstderr.encoding=UTF-8", "-jar", "programa.jar") : null;
            case "Dart":
                return Directory.Exists(Path.Combine(raiz, "bin")) && Directory.GetFiles(Path.Combine(raiz, "bin"), "*.dart") is [var dart] ? new("", "dart", "run", "bin/" + Path.GetFileName(dart)) : null;
            case "Go":
                var go = fontes.Where(a => a.Extension == ".go" && a.DirectoryName == raiz && !DeTeste(a.Name)).ToList();
                if (go.Count == 0 && fontes.Where(a => a.Extension == ".go" && a.Directory!.Parent!.FullName == Path.Combine(raiz, "cmd") && ComecoEmGo().IsMatch(Ler(a))).ToList() is [var unico] && !NomeEstranho().IsMatch(unico.Directory!.Name))
                    return new($"go build -o programa{Exe} ./cmd/{unico.Directory!.Name}", "programa" + Exe);
                string oque = File.Exists(Path.Combine(raiz, "go.mod")) ? "." : Nomes(raiz, go);
                return go.Any(a => ComecoEmGo().IsMatch(Ler(a))) && !TemTela(fontes, [".go"]) ? new($"go build -o programa{Exe} {oque}", "programa" + Exe) : null;
            case "Rust":
                return File.Exists(Path.Combine(raiz, "src", "main.rs")) && (NomeNoCargo().Matches(File.ReadAllText(Path.Combine(raiz, "Cargo.toml")).ReplaceLineEndings("\n")) is { Count: > 0 } nomes ? nomes.FirstOrDefault(n => n.Value.StartsWith("[[")) ?? nomes[0] : Match.Empty) is { Success: true } cargo
                    ? new("cargo build --quiet --target-dir ../alvo", Path.Combine("..", "alvo", "debug", cargo.Groups["nome"].Value + Exe)) : null;
            case "Java" or "Geral" when !File.Exists(Path.Combine(raiz, "pom.xml")) && !fontes.Any(a => a.Name.StartsWith("build.gradle")):
                return EmJava(raiz, fontes);
            case "C++" when !File.Exists(Path.Combine(raiz, "CMakeLists.txt")) && !File.Exists(Path.Combine(raiz, "Makefile")):
                var c = fontes.Where(a => a.Extension is ".c" or ".cpp" or ".cc" && !DeTeste(a.Name)).ToList();
                return c.Count(a => ComecoEmC().IsMatch(Ler(a))) == 1 && CompiladorDeC.Montar(raiz, Nomes(raiz, c), c.All(a => a.Extension == ".c"), "programa" + Exe) is { Length: > 0 } compilar ? new(compilar, "programa" + Exe) : null;
            default:
                return null;
        }
    }

    private static Jeito? EmJava(string raiz, List<FileInfo> fontes)
    {
        var java = fontes.Where(a => a.Extension == ".java").ToList();
        var comecos = java.Where(a => ComecoEmJava().IsMatch(Ler(a))).ToList();
        if (TemTela(java, [".java"]) || (comecos.Count == 1 ? comecos[0] : comecos.Find(a => a.Name is "Main.java" or "App.java" or "Program.java")) is not { } comeco)
            return null;
        string pacote = Pacote().Match(Ler(comeco)).Groups["nome"].Value, classe = Path.GetFileNameWithoutExtension(comeco.Name);
        return new($"javac -encoding UTF-8 -d saida {Nomes(raiz, java)}", "java", "-Dstdout.encoding=UTF-8", "-Dstderr.encoding=UTF-8", "-cp", "saida", pacote == "" ? classe : $"{pacote}.{classe}");
    }

    // O único com a marca de quem é chamado ou, entre vários, o de nome mais comum; com dúvida, nenhum
    private static string? Comeco(string raiz, List<FileInfo> fontes, string[] finais, string[] nomes, Regex marca)
    {
        if (TemTela(fontes, finais))
            return null;
        var daPasta = fontes.Where(a => finais.Contains(a.Extension) && a.DirectoryName == raiz && !DeTeste(a.Name)).ToList();
        var marcados = daPasta.Where(a => marca.IsMatch(Ler(a))).ToList();
        return marcados.Count == 1 ? marcados[0].Name : nomes.FirstOrDefault(n => marcados.Any(a => a.Name == n));
    }

    private static bool DeTeste(string nome) => nome.StartsWith("test") || nome.Contains(".test.") || nome.Contains(".spec.") || nome.Contains("_test.") || nome.Contains(".config.") || nome is "setup.py" or "conftest.py";

    private static bool TemTela(List<FileInfo> fontes, string[] finais) => fontes.Any(a => finais.Contains(a.Extension) && ComJanelaOuServidor().IsMatch(Ler(a)));

    // O package.json diz por onde o programa começa: "bin", o "start" ou "main"
    private static string? DoPacote(string raiz, List<FileInfo> fontes)
    {
        string arquivo = Path.Combine(raiz, "package.json");
        if (!File.Exists(arquivo))
            return null;
        try
        {
            using var lido = JsonDocument.Parse(File.ReadAllText(arquivo));
            var pacote = lido.RootElement;
            string? bin = !pacote.TryGetProperty("bin", out var b) ? null : b.ValueKind == JsonValueKind.Object ? b.EnumerateObject().Select(x => x.Value.GetString()).FirstOrDefault() : b.GetString();
            string? comecar = pacote.TryGetProperty("scripts", out var scripts) && scripts.TryGetProperty("start", out var s) && ScriptDoNode().Match(s.GetString() ?? "") is { Success: true } m ? m.Groups["arquivo"].Value : null;
            string? principal = pacote.TryGetProperty("main", out var p) ? p.GetString() : null;
            return new[] { bin, comecar, principal }.FirstOrDefault(a => a is not null && fontes.Any(f => f.FullName == Path.GetFullPath(a, raiz)) && !ComJanelaOuServidor().IsMatch(File.ReadAllText(Path.Combine(raiz, a))) && ComecoEmNode().IsMatch(File.ReadAllText(Path.Combine(raiz, a))));
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or IOException)
        {
            return null;
        }
    }

    private static string Nomes(string raiz, IEnumerable<FileInfo> arquivos) => string.Join(' ', arquivos.Select(a => $"\"{Path.GetRelativePath(raiz, a.FullName)}\""));

    private static string Ler(FileInfo arquivo) => File.ReadAllText(arquivo.FullName);
}
