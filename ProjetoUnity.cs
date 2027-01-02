using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DevJR;

/// <summary>
/// Confere os scripts de um projeto Unity sem o Unity: a sintaxe, pelo compilador do .NET na versão do C# que o Unity aceita, e os enganos que ele só mostra (ou nem mostra) com o jogo aberto.
/// Não sabe se um nome da biblioteca do Unity existe.
/// </summary>
public static partial class ProjetoUnity
{
    public const string Nome = "Unity", Comando = "conferir-unity";
    private const string Ressalva = "(Conferido sem o Unity: a sintaxe e os enganos comuns. Se um nome da biblioteca do Unity existe, e o jogo em si, só abrindo lá)";
    private static readonly string[] DoEditor = ["Library", "Temp", "Logs", "UserSettings", "Build", "Builds"];
    // Os avisos do Unity que aparecem quase sempre, e o que cada um recebe
    private static readonly Dictionary<string, string> Avisos = ((string[])["Awake", "Start", "Update", "FixedUpdate", "LateUpdate", "OnEnable", "OnDisable", "OnDestroy", "OnGUI", "OnValidate", "OnDrawGizmos", "OnBecameVisible", "OnBecameInvisible",
        "OnMouseDown", "OnMouseUp", "OnMouseEnter", "OnMouseExit", "OnMouseOver", "OnMouseDrag", "OnApplicationQuit"]).ToDictionary(a => a, _ => "")
        .Concat(((string[])["Enter", "Stay", "Exit"]).SelectMany(q => new KeyValuePair<string, string>[] { new($"OnCollision{q}", "Collision"), new($"OnCollision{q}2D", "Collision2D"), new($"OnTrigger{q}", "Collider"), new($"OnTrigger{q}2D", "Collider2D") })).ToDictionary();

    public static bool Serve(string pasta) => File.Exists(Path.Combine(pasta, "ProjectSettings", "ProjectVersion.txt")) && Directory.Exists(Path.Combine(pasta, "Assets"));

    /// <summary>As pastas que o próprio Unity gera.</summary>
    public static bool Ignorar(DirectoryInfo dentro) => DoEditor.Contains(dentro.Name, StringComparer.OrdinalIgnoreCase) && Serve(dentro.Parent!.FullName);

    [GeneratedRegex("""//[^\n]*|/\*.*?\*/|@"(?:[^"]|"")*"|"(?:\\.|[^"\\\n])*"|'(?:\\.|[^'\\\n])'""", RegexOptions.Singleline)]
    private static partial Regex ComentarioOuTexto();

    [GeneratedRegex(@"(?<antes>(?:\b\w+\s+)*)\bclass\s+(?<nome>\w+)(?<generica>\s*<)?(?:(?!\bwhere\b)[^{;:])*:\s*(?<mae>[\w.]+)")]
    private static partial Regex Classe();

    [GeneratedRegex(@"(?<publico>\bpublic\s+)?(?:\b(?:override|virtual|async)\s+)*\b(?:void|IEnumerator)\s+(?<nome>\w+)\s*\((?<recebe>[^)]*)\)")]
    private static partial Regex Metodo();

    [GeneratedRegex(@"\bRigidbody(?:2D)?\s+(?<nome>\w+)")]
    private static partial Regex Corpo();

    // O que veio pronto de outras pessoas não é da pessoa para consertar
    [GeneratedRegex(@"^Assets/(?:Plugins|TextMesh Pro|Samples)/")]
    private static partial Regex DeFora();

    [GeneratedRegex(@"m_EditorVersion:\s*(?<ano>\d+)")]
    private static partial Regex Versao();

    [GeneratedRegex(@"(?<![\w.])(?:UnityEngine\s*\.\s*)?Input\s*\.\s*(?:Get\w+|mousePosition|anyKey\w*|touch\w*|acceleration)")]
    private static partial Regex EntradaAntiga();

    [GeneratedRegex(@"^(?<lugar>.+\(\d+,\d+\)): error (?<codigo>CS\d+): (?<texto>.+)$", RegexOptions.Multiline)]
    private static partial Regex Erro();

    public static async Task<ResultadoDaAcao> ConferirAsync(string raiz, IEnumerable<FileInfo> arquivos, string temporaria, CancellationToken cancelado)
    {
        var todos = arquivos.Where(a => a.FullName.StartsWith(Path.Combine(raiz, "Assets") + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)).ToList();
        var fontes = todos.Where(a => a.Extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)).Select(a => (Arquivo: a, Codigo: SemTextos(File.ReadAllText(a.FullName)))).ToList();
        var erros = await SintaxeAsync(raiz, todos.Where(a => a.Extension == ".cs"), temporaria, cancelado);
        var avisos = new List<string>();
        foreach (var a in todos.Where(a => a.Extension is ".asmdef" or ".inputactions"))
            try
            {
                using var _ = JsonDocument.Parse(File.ReadAllText(a.FullName));
            }
            catch (JsonException e)
            {
                erros.Add($"{Onde(raiz, a)}:{e.LineNumber + 1}: o JSON está com erro");
            }

        int versao = int.Parse(Versao().Match(File.ReadAllText(Path.Combine(raiz, "ProjectSettings", "ProjectVersion.txt"))).Groups["ano"].Value is { Length: > 0 } ano ? ano : "0");
        string ajustes = Texto(raiz, "ProjectSettings", "ProjectSettings.asset"), pacotes = Texto(raiz, "Packages", "manifest.json");
        if (pacotes != "")
            pacotes += Texto(raiz, "Packages", "packages-lock.json");      // os que vieram junto com outro
        var comportamentos = fontes.SelectMany(f => Classe().Matches(f.Codigo)).Where(c => c.Groups["mae"].Value.Split('.')[^1] == "MonoBehaviour" && !c.Groups["generica"].Success).Select(c => c.Groups["nome"].Value).ToHashSet();
        // Duas classes com o mesmo nome, em namespaces diferentes: não dá para saber de qual se fala
        comportamentos.RemoveWhere(n => fontes.Sum(f => Regex.Matches(f.Codigo, $@"(?<!partial\s+)\bclass\s+{n}\b").Count) > 1);
        foreach (var (arquivo, codigo) in fontes.Where(f => !DeFora().IsMatch(Onde(raiz, f.Arquivo))))
        {
            // Dentro de um #if, o código é para outra versão ou outro pacote
            bool Condicional(string simbolo) => Regex.IsMatch(codigo, $@"#(?:el)?if[^\n]*{simbolo}");
            void Errou(int posicao, string oque) => erros.Add($"{Onde(raiz, arquivo)}:{codigo.AsSpan(0, posicao).Count('\n') + 1}: {oque}");
            void Avisar(int posicao, string oque) => avisos.Add($"AVISO {Onde(raiz, arquivo)}:{codigo.AsSpan(0, posicao).Count('\n') + 1}: {oque}");

            var classes = Classe().Matches(codigo).Where(c => c.Groups["mae"].Value.Split('.')[^1] is "MonoBehaviour" or "ScriptableObject" && !c.Groups["antes"].Value.Contains("abstract") && !c.Groups["generica"].Success).ToList();
            string nome = Path.GetFileNameWithoutExtension(arquivo.Name);
            if (classes.Count > 0 && classes.All(c => c.Groups["nome"].Value != nome && !(c.Groups["antes"].Value.Contains("partial") && fontes.Any(f => Path.GetFileNameWithoutExtension(f.Arquivo.Name) == c.Groups["nome"].Value))))
                Errou(classes[0].Index, $"o arquivo precisa ter o nome da classe ({classes[0].Groups["nome"].Value}.cs), senão o Unity não deixa pôr o script num objeto");
            foreach (Match classe in Classe().Matches(codigo))
                if (classe.Groups["mae"].Value.Split('.')[^1] == "MonoBehaviour" || comportamentos.Contains(classe.Groups["mae"].Value))
                    DosAvisos(codigo, classe.Index, FimDaClasse(codigo, classe.Index), Errou, metodo => fontes.Any(f => Regex.IsMatch(f.Codigo, $@"\.\s*{metodo}\s*\(")));
            foreach (Match novo in Regex.Matches(codigo, @"\bnew\s+(?<nome>\w+)\s*\("))
                if (comportamentos.Contains(novo.Groups["nome"].Value))
                    Errou(novo.Index, $"{novo.Groups["nome"].Value} é um MonoBehaviour e não se cria com new: use gameObject.AddComponent<{novo.Groups["nome"].Value}>() ou Instantiate de um prefab");
            if (Regex.Match(codigo, @"(?:\bget\s*;|\{)\s*(?:(?:private|protected|internal|public)\s+)*init\s*;|\brecord\s+\w+\s*\(") is { Success: true } init && !fontes.Any(f => f.Codigo.Contains("IsExternalInit")))
                Errou(init.Index, "o Unity não traz a classe de que o init e o record com parênteses precisam: use set ou private set");
            if (EntradaAntiga().Match(codigo) is { Success: true } entrada && ajustes.Contains("activeInputHandler: 1") && !Condicional("ENABLE_"))
                Errou(entrada.Index, "o projeto só aceita a entrada nova (Input System): com UnityEngine.Input o jogo dá erro. Use Keyboard.current, Mouse.current ou InputAction");
            if (codigo.IndexOf("using UnityEngine.InputSystem", StringComparison.Ordinal) is >= 0 and var nova && pacotes != "" && !pacotes.Contains("com.unity.inputsystem") && !Condicional("ENABLE_INPUT_SYSTEM"))
                Errou(nova, "falta o pacote com.unity.inputsystem em Packages/manifest.json: use UnityEngine.Input ou peça à pessoa para instalá-lo");
            if (codigo.IndexOf("using TMPro", StringComparison.Ordinal) is >= 0 and var letras && pacotes != "" && !pacotes.Contains("com.unity.textmeshpro") && !(versao >= 2023 && pacotes.Contains("com.unity.ugui")) && !Condicional("TMP"))
                Errou(letras, "falta o pacote com.unity.textmeshpro em Packages/manifest.json");
            // Outras classes também têm velocity, e nelas o nome não mudou
            string corpo = $@"(?:\b(?:{string.Join('|', Corpo().Matches(codigo).Select(c => c.Groups["nome"].Value).Append("rigidbody").Distinct())})|<Rigidbody(?:2D)?>\s*\(\s*\))\s*\.\s*";
            if (versao is > 0 and < 6000 && !Condicional("UNITY_6000") && Regex.Match(codigo, corpo + @"linearVelocity\b") is { Success: true } veloz)
                Errou(veloz.Index, $"linearVelocity só existe a partir do Unity 6; neste (o {versao}), use velocity");
            if (versao >= 6000 && !Condicional("UNITY_6000") && Regex.Match(codigo, corpo + @"velocity\b") is { Success: true } antiga)
                Avisar(antiga.Index, "no Unity 6, velocity do Rigidbody virou linearVelocity");
            if (codigo.IndexOf("using UnityEditor", StringComparison.Ordinal) is >= 0 and var editor && !Condicional("UNITY_EDITOR") && !SoNoEditor(arquivo.Directory!, raiz))
                Avisar(editor, "UnityEditor não existe no jogo pronto: ponha o script numa pasta Editor ou entre #if UNITY_EDITOR e #endif");
        }
        return new(erros.Count == 0, string.Join('\n', erros.Concat(avisos).Append(Ressalva)));
    }

    // O Unity chama pelo nome exato, e não avisa quando ele está errado: o método só nunca roda
    private static void DosAvisos(string codigo, int comeco, int fim, Action<int, string> errou, Func<string, bool> chamado)
    {
        foreach (Match m in Metodo().Matches(codigo).Where(m => m.Index > comeco && m.Index < fim))
        {
            if (m.Groups["publico"].Success && chamado(m.Groups["nome"].Value))
                continue;      // um método comum da própria pessoa
            string nome = m.Groups["nome"].Value, recebe = Regex.Replace(m.Groups["recebe"].Value, @"\[[^\]]*\]", "").Trim();
            if (Avisos.TryGetValue(nome, out string? espera))
            {
                string tipo = Regex.Split(recebe, @"\s+")[0].Split('.')[^1];
                if (recebe != "" && tipo != espera)
                    errou(m.Index, espera == "" ? $"{nome} não recebe nada: assim o Unity não o chama" : $"{nome} recebe {espera}, e não {tipo}: assim o Unity não o chama");
            }
            else if (Avisos.Keys.FirstOrDefault(a => a.Equals(nome, StringComparison.OrdinalIgnoreCase)) is { } certo && Regex.Matches(codigo, $@"\b{nome}\b").Count == 1)
                errou(m.Index, $"o Unity nunca chama {nome}: o nome certo é {certo}");
        }
    }

    // Sem comentários e textos, basta contar as chaves
    private static int FimDaClasse(string codigo, int comeco)
    {
        int fundo = 0;
        for (int i = comeco; i < codigo.Length; i++)
            if (codigo[i] == '{')
                fundo++;
            else if (codigo[i] == '}' && --fundo <= 0)
                return i;
        return codigo.Length;
    }

    // Uma pasta Editor, ou um .asmdef que só vale no editor
    private static bool SoNoEditor(DirectoryInfo pasta, string raiz)
    {
        for (var p = pasta; p is not null && p.FullName.Length > raiz.Length; p = p.Parent)
            if (p.Name.Equals("Editor", StringComparison.OrdinalIgnoreCase) || p.EnumerateFiles("*.asmdef").Any(a => Regex.IsMatch(File.ReadAllText(a.FullName), @"""includePlatforms""\s*:\s*\[\s*""Editor""\s*\]")))
                return true;
        return false;
    }

    // Sem a biblioteca do Unity só dá para conferir a sintaxe. O compilador para nela quando há erro; se reclama da biblioteca que falta (CS0518), passou dela
    private static async Task<List<string>> SintaxeAsync(string raiz, IEnumerable<FileInfo> fontes, string temporaria, CancellationToken cancelado)
    {
        string[] quais = [.. fontes.Select(f => f.FullName)];
        if (quais.Length == 0 || Compilador() is not { } compilador)
            return [];
        Directory.CreateDirectory(temporaria);
        string lista = Path.Combine(temporaria, "lista.rsp");
        // O C# 9 é o do Unity, do 2021 ao 6
        await File.WriteAllLinesAsync(lista, [.. (string[])["-nologo", "-noconfig", "-nostdlib", "-target:library", "-langversion:9", "-preferreduilang:pt-BR", "-utf8output", "-define:UNITY_EDITOR;UNITY_5_3_OR_NEWER;UNITY_2021_3_OR_NEWER;ENABLE_INPUT_SYSTEM;ENABLE_LEGACY_INPUT_MANAGER", $"-out:\"{Path.Combine(temporaria, "nada.dll")}\""], .. quais.Select(q => $"\"{q}\"")], cancelado);
        var inicio = new ProcessStartInfo("dotnet", ["exec", compilador, "@" + lista]) { WorkingDirectory = raiz, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = System.Text.Encoding.UTF8 };
        using var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        processo.StandardInput.Close();
        Task<string> saida = processo.StandardOutput.ReadToEndAsync(cancelado), erro = processo.StandardError.ReadToEndAsync(cancelado);
        try
        {
            await processo.WaitForExitAsync(cancelado);
        }
        finally
        {
            await Processos.EncerrarAsync(processo);
        }
        await erro;
        string texto = (await saida).ReplaceLineEndings("\n");
        bool passou = texto.Contains("error CS0518");
        return [.. Erro().Matches(texto).Where(e => !passou || e.Groups["codigo"].Value == "CS8773").Select(e => $"{Path.GetRelativePath(raiz, Path.GetFullPath(e.Groups["lugar"].Value, raiz)).Replace('\\', '/')}: {e.Groups["codigo"].Value}: {e.Groups["texto"].Value}").Distinct()];
    }

    // O compilador vem com o SDK do .NET
    private static string? Compilador()
    {
        if (Linguagens.Onde(AppContext.BaseDirectory, "dotnet") is not { } dotnet)
            return null;
        string pasta = Path.Combine(Path.GetDirectoryName(new FileInfo(dotnet).ResolveLinkTarget(true)?.FullName ?? dotnet)!, "sdk");
        return !Directory.Exists(pasta) ? null : Directory.GetDirectories(pasta).Select(p => Path.Combine(p, "Roslyn", "bincore", "csc.dll")).Where(File.Exists)
            .MaxBy(c => Version.TryParse(Path.GetFileName(c.Split(Path.DirectorySeparatorChar)[^4]).Split('-')[0], out var v) ? v : new Version());
    }

    // Comentários e textos viram espaços, para as linhas e as posições continuarem as mesmas
    private static string SemTextos(string codigo) => ComentarioOuTexto().Replace(codigo, m => Regex.Replace(m.Value, @"[^\n]", " "));

    private static string Onde(string raiz, FileInfo a) => Path.GetRelativePath(raiz, a.FullName).Replace('\\', '/');

    private static string Texto(params string[] caminho) => File.Exists(Path.Combine(caminho)) ? File.ReadAllText(Path.Combine(caminho)) : "";
}
