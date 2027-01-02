using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace DevJR;

/// <summary>PowerShell, bash e .bat: confere a escrita sem executar, e mostra a ajuda de um comando que existe no computador.</summary>
public static partial class ScriptsDoProjeto
{
    /// <summary>No lugar do comando da pasta, quando ela é de scripts.</summary>
    public const string Comando = "conferir-scripts";
    private const int LetrasDaAjuda = 7000;
    private static readonly TimeSpan Prazo = TimeSpan.FromSeconds(40);
    private static readonly byte[] Bom = [0xEF, 0xBB, 0xBF];

    [GeneratedRegex(@"^\s*#requires\s+-version\s+[7-9]", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    internal static partial Regex ParaA7();

    [GeneratedRegex(@"^[ \t]*:(?<nome>[\w.-]+)", RegexOptions.Multiline)]
    private static partial Regex Marca();

    [GeneratedRegex(@"\b(goto\s+:?|call\s+:)(?<nome>[\w.-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex Pulo();

    [GeneratedRegex(@"^[ \t]*@?(rem\b|::|echo\b).*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex SoTexto();

    [GeneratedRegex(@"^[ \t]*@?(rem\b|::).*$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex Comentario();

    [GeneratedRegex(@"\bfor\b[^\n]*?(?<![%\w])%(?<letra>[A-Za-z])\s+in\s*\(", RegexOptions.IgnoreCase)]
    private static partial Regex LacoDaJanela();

    [GeneratedRegex(@"^[ \t]*@?setlocal(?:[ \t]+(?:Enable|Disable)(?:Extensions|DelayedExpansion))*[ \t]+(?!(?:Enable|Disable)(?:Extensions|DelayedExpansion)\b)(?<nome>[A-Za-z]+)", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex OpcaoDoSetlocal();

    // echo Uso: copiar <origem>, fora de aspas
    [GeneratedRegex(@"\becho\b(?:[^""\n&|<>]|""[^""\n]*"")*(?<!\^)(?<sinal><\w+>)", RegexOptions.IgnoreCase)]
    private static partial Regex EcoComSinal();

    [GeneratedRegex(@"\bif\s+(?:/i\s+)?(?:not\s+)?(?:(?:exist|defined|errorlevel)\s+(?:""[^""\n]*""|[^\s""]\S*)|(?:""[^""\n]*""|[^\s=""]+)\s*==\s*(?:""[^""\n]*""|[^\s""]\S*))\s+then\b", RegexOptions.IgnoreCase)]
    private static partial Regex SeComThen();

    [GeneratedRegex(@"\bset\s+""?(?<nome>\w+)=[%!]+\k<nome>[%!]+\s*\+\s*\d", RegexOptions.IgnoreCase)]
    private static partial Regex SomaSemConta();

    [GeneratedRegex(@"\bset\s+(?:/\w\s+)?""?(?<nome>\w+)\s*[-+*/]?=", RegexOptions.IgnoreCase)]
    private static partial Regex Mudada();

    [GeneratedRegex(@"(?<=[\s{(;=])\\\$\w")]
    private static partial Regex CifraoComBarra();

    [GeneratedRegex(@"\b(powershell|pwsh)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ChamaPowerShell();

    [GeneratedRegex(@"\bif\s+(?:/i\s+)?(?:not\s+)?""?%(?<nome>[A-Za-z_]\w*)%", RegexOptions.IgnoreCase)]
    private static partial Regex SeComVariavel();

    [GeneratedRegex(@"\\%%~f(?<letra>[A-Za-z])(?![A-Za-z])")]
    private static partial Regex CaminhoDentroDeOutro();

    [GeneratedRegex(@"!(?<nome>\w+)!")]
    private static partial Regex ComExclamacao();

    // A letra do laço, e quantas ele cria: com tokens, também as seguintes
    [GeneratedRegex(@"\bfor\b(?<opcoes>[^\n]*?)%%(?<letra>[A-Za-z])\s+in\b", RegexOptions.IgnoreCase)]
    private static partial Regex Laco();

    [GeneratedRegex(@"%%~(?<corpo>[A-Za-z]+)")]
    private static partial Regex ParteDoLaco();

    [GeneratedRegex(@"^[A-Za-z][\w.+-]{0,60}$")]
    private static partial Regex NomeDeComando();

    // O "man" separa o negrito com letras apagadas
    [GeneratedRegex(@".\x08|\x1B\[[0-9;]*m")]
    private static partial Regex Negrito();

    public static async Task<ResultadoDaAcao> ConferirAsync(string raiz, IEnumerable<FileInfo> arquivos, string temporaria, CancellationToken cancelado)
    {
        var grupos = arquivos.ToLookup(a => a.Extension.ToLowerInvariant() switch { ".ps1" or ".psm1" => "ps", ".sh" or ".bash" => "sh", ".bat" or ".cmd" => "bat", _ => "" });
        List<string> erros = [], avisos = [];
        foreach (var a in grupos["bat"])
            erros.AddRange(DoBat(a).Select(e => Nome(a) + ": " + e));
        await DoPowerShellAsync();
        await DoShellAsync();
        return new(erros.Count == 0, string.Join('\n', erros.Concat(avisos)));

        async Task DoPowerShellAsync()
        {
            var todos = grupos["ps"].ToList();
            if (todos.Count == 0)
                return;
            bool sete = todos.Any(a => ParaA7().IsMatch(File.ReadAllText(a.FullName)));
            foreach (var a in todos.Where(a => !sete && File.ReadAllBytes(a.FullName) is var b && b.Any(x => x > 127) && !b.AsSpan().StartsWith(Bom)))
                avisos.Add($"AVISO {Nome(a)}: tem acentos e não tem BOM; no Windows PowerShell 5.1 eles saem trocados. Na versão 7 não há problema");
            string[] quais = sete || !OperatingSystem.IsWindows() ? ["pwsh"] : ["powershell", "pwsh"];
            if (quais.FirstOrDefault(q => Linguagens.Onde(raiz, q) is not null) is not { } programa)
            {
                avisos.Add("AVISO: o PowerShell não está instalado, e os .ps1 não foram conferidos");
                return;
            }
            Directory.CreateDirectory(temporaria);
            string script = Path.Combine(temporaria, "conferir.ps1"), lista = Path.Combine(temporaria, "lista.txt");
            await using (var de = typeof(ScriptsDoProjeto).Assembly.GetManifestResourceStream("ConferirScripts.ps1")!)
            await using (var para = File.Create(script))
                await de.CopyToAsync(para, cancelado);
            await File.WriteAllLinesAsync(lista, todos.Select(Nome), cancelado);
            string[] antes = OperatingSystem.IsWindows() ? ["-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File"] : ["-NoProfile", "-NonInteractive", "-File"];
            var (codigo, texto) = await LerAsync(programa, [.. antes, script, raiz, lista], raiz, cancelado);
            foreach (string linha in texto.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                (linha.StartsWith("AVISO") || codigo == 0 ? avisos : erros).Add(linha);
            if (codigo != 0 && programa == "powershell")
                erros.Add("(Conferido no Windows PowerShell 5.1. Se o script é para a versão 7, ponha #requires -Version 7 na primeira linha.)");
        }

        async Task DoShellAsync()
        {
            foreach (var a in grupos["sh"])
            {
                if (File.ReadAllBytes(a.FullName).Contains((byte)'\r'))
                    erros.Add($"{Nome(a)}: as linhas terminam em CRLF, do Windows, e no Linux o script falha com $'\\r'. Grave com LF");
                string texto = (await File.ReadAllTextAsync(a.FullName, cancelado)).Replace("\r", "");
                // Pela entrada, para servir também ao bash do WSL, que não conhece os caminhos do Windows
                string[]? como = Linguagens.Onde(raiz, "bash") is { } bash ? [bash, "-n"] : null;
                if (como is null)
                {
                    avisos.Add("AVISO: o bash não está instalado, e os .sh não foram conferidos");
                    return;
                }
                var (codigo, saida) = await LerAsync(como[0], como[1..], raiz, cancelado, texto);
                if (codigo != 0)
                    erros.Add($"{Nome(a)}: {saida.Trim()}");
            }
        }

        string Nome(FileInfo a) => Path.GetRelativePath(raiz, a.FullName);
    }

    public static List<string> ArmadilhasDoBat(string arquivo) =>
        Path.GetExtension(arquivo).ToLowerInvariant() is ".bat" or ".cmd" && new FileInfo(arquivo) is { Exists: true } achado ? [.. DoBat(achado), .. DicasDoBat(Comentario().Replace(File.ReadAllText(achado.FullName), ""))] : [];

    public static bool BatComPowerShell(string arquivo) =>
        Path.GetExtension(arquivo).ToLowerInvariant() is ".bat" or ".cmd" && File.Exists(arquivo) && ChamaPowerShell().IsMatch(Comentario().Replace(File.ReadAllText(arquivo), ""));

    private static readonly HashSet<string> DoCmd = new(["errorlevel", "cd", "date", "time", "random"], StringComparer.OrdinalIgnoreCase);

    // Podem ser de propósito: só ajudam quando o teste já deu errado
    private static IEnumerable<string> DicasDoBat(string texto)
    {
        if (SomaSemConta().Match(texto) is { Success: true } soma)
            yield return $"somar pede set /a {soma.Groups["nome"].Value}+=1; sem /a, o set guarda o texto";
        var postas = Mudada().Matches(texto).Select(m => m.Groups["nome"].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (SeComVariavel().Matches(texto).Select(m => m.Groups["nome"].Value).FirstOrDefault(n => !postas.Contains(n) && Environment.GetEnvironmentVariable(n) is null && !DoCmd.Contains(n)) is { } vazia)
            yield return $"%{vazia}% não existe: o if fica sem um dos lados. Os argumentos são %~1, %~2..., e a falta de um se vê com if \"%~2\"==\"\"";
        if (CaminhoDentroDeOutro().Match(texto) is { Success: true } inteiro)
            yield return $"%%~f{inteiro.Groups["letra"].Value} é o caminho inteiro e não cabe depois de uma pasta; só o nome com a extensão é %%~nx{inteiro.Groups["letra"].Value}";
        if (CifraoComBarra().IsMatch(texto))
            yield return "no .bat, o $ do PowerShell não leva \\ antes: $_.Name, e não \\$_.Name";
        HashSet<string> mudadas = new(StringComparer.OrdinalIgnoreCase);
        int dentro = 0;
        List<string> bloco = [];
        foreach (string linha in texto.Split('\n').Select(l => l.Trim()))
        {
            bool fecha = linha.StartsWith(')'), abre = linha.EndsWith('(');
            if (dentro == 0 && !(abre && linha.Contains("for ", StringComparison.OrdinalIgnoreCase)))
                continue;
            dentro += (abre ? 1 : 0) - (fecha ? 1 : 0);
            bloco.Add(linha);
            foreach (Match m in Mudada().Matches(linha))
                mudadas.Add(m.Groups["nome"].Value);
            if (dentro > 0)
                continue;
            if (mudadas.FirstOrDefault(n => bloco.Skip(1).Any(l => l.Contains($"%{n}%", StringComparison.OrdinalIgnoreCase))) is { } lida)
                yield return $"dentro do laço, %{lida}% ainda tem o valor de antes dele; use !{lida}!, com setlocal EnableDelayedExpansion no começo";
            mudadas.Clear();
            bloco.Clear();
        }
    }

    private static IEnumerable<string> DoBat(FileInfo arquivo)
    {
        byte[] bytes = File.ReadAllBytes(arquivo.FullName);
        string texto = Encoding.UTF8.GetString(bytes), codigo = SoTexto().Replace(texto.ReplaceLineEndings("\n"), "");
        var marcas = Marca().Matches(texto.ReplaceLineEndings("\n")).Select(m => m.Groups["nome"].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (bytes.AsSpan().StartsWith(Bom))
            yield return "começa com BOM, e a primeira linha falha. Grave em UTF-8 sem BOM";
        if (marcas.Count > 0 && Regex.IsMatch(texto, @"(?<!\r)\n"))
            yield return "tem linhas terminadas só em LF, e goto e call podem não achar a marca. Grave com CRLF";
        foreach (string nome in Pulo().Matches(codigo).Select(m => m.Groups["nome"].Value).Distinct(StringComparer.OrdinalIgnoreCase).Where(n => !n.Equals("eof", StringComparison.OrdinalIgnoreCase) && !marcas.Contains(n)))
            yield return $"vai para :{nome}, que não existe no arquivo";
        string semComentario = Comentario().Replace(texto, "");
        if (LacoDaJanela().Match(semComentario) is { Success: true } laco1)
            yield return $"num arquivo, o for usa %%{laco1.Groups["letra"].Value}, com dois %, no for e dentro dele";
        if (SeComThen().IsMatch(semComentario))
            yield return "o if do .bat não tem then: if \"%~1\"==\"\" (comandos) else (outros), com os parênteses";
        if (OpcaoDoSetlocal().Match(semComentario) is { Success: true } opcao)
            yield return $"setlocal não conhece \"{opcao.Groups["nome"].Value}\"; as opções são uma palavra só: EnableExtensions EnableDelayedExpansion";
        if (EcoComSinal().Match(semComentario) is { Success: true } eco)
            yield return $"no echo, {eco.Groups["sinal"].Value} redireciona a saída: escreva ^{eco.Groups["sinal"].Value.Replace(">", "^>")}";
        // Sem isto, o cmd não acusa nada: usa o texto como está, e o script só dá o resultado errado
        if (!texto.Contains("EnableDelayedExpansion", StringComparison.OrdinalIgnoreCase) && !texto.Contains("/v", StringComparison.OrdinalIgnoreCase)
            && ComExclamacao().Matches(semComentario).Select(m => m.Groups["nome"].Value).FirstOrDefault(n => Regex.IsMatch(texto, $@"\bset\s+(/\w\s+)?""?{n}\s*[-+*/]?=", RegexOptions.IgnoreCase)) is { } variavel)
            yield return $"!{variavel}! só vale com setlocal EnableDelayedExpansion no começo; sem ele, sai como texto";
        var letras = new HashSet<char>();
        foreach (Match laco in Laco().Matches(codigo))
        {
            char letra = laco.Groups["letra"].Value[0];
            letras.UnionWith(Enumerable.Range(letra, laco.Groups["opcoes"].Value.Contains("tokens", StringComparison.OrdinalIgnoreCase) ? 26 : 1).Select(i => (char)i));
        }
        if (letras.Count > 0 && ParteDoLaco().Matches(codigo).FirstOrDefault(m => !TemALetra(m.Groups["corpo"].Value)) is { } parte)
            yield return $"{parte.Value} não tem a letra de nenhum for deste arquivo (maiúscula e minúscula são diferentes). Com for %%f, o nome é %%~nf e a extensão, %%~xf";

        // Depois da letra pode vir texto: em %%~dpfdados, o laço é f
        bool TemALetra(string corpo) => corpo.Select((c, i) => letras.Contains(c) && corpo[..i].All(x => "fdpnxsatz".Contains(char.ToLowerInvariant(x)))).Any(serve => serve);
    }

    /// <summary>A ajuda do próprio sistema. O comando perguntado nunca é executado.</summary>
    public static async Task<ResultadoDaAcao> VerComandoAsync(string raiz, string nome, string filtro, CancellationToken cancelado)
    {
        nome = nome.Trim();
        if (!NomeDeComando().IsMatch(nome))
            return new(false, "mande só o nome do comando, sem parâmetros");
        // Fora da pasta do projeto: o Windows procura primeiro onde está, e um robocopy.bat da pessoa seria executado
        string texto = "", parecidos = "", fora = OperatingSystem.IsWindows() ? Environment.SystemDirectory : "/";
        if (nome.Contains('-') && (OperatingSystem.IsWindows() ? "powershell" : "pwsh") is var ps && Linguagens.Onde(raiz, ps) is not null)
        {
            // O Get-Help sem nome exato procuraria parecidos
            string pedido = $"[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false); if (Get-Command '{nome}' -ErrorAction SilentlyContinue) {{ Get-Help '{nome}' -Full | Out-String -Width 160 }} else {{ 'PARECIDOS: ' + ((Get-Command '*{nome.Split('-')[^1]}*' -ErrorAction SilentlyContinue | Select-Object -First 25).Name -join ', ') }}";
            texto = (await LerAsync(ps, ["-NoProfile", "-NonInteractive", "-Command", pedido], fora, cancelado)).Texto;
            if (texto.StartsWith("PARECIDOS: "))
                (texto, parecidos) = ("", texto[11..].Trim());       // pode ser do Linux, como ssh-keygen
        }
        else if (OperatingSystem.IsWindows())
        {
            // O "help" só conhece os comandos do próprio Windows, e não abre outro programa
            var (_, doCmd) = await LerAsync("cmd.exe", ["/d", "/c", "chcp 65001 >nul & help " + nome], fora, cancelado);
            texto = doCmd.Contains("/?\"") || doCmd.Contains("/?'") ? "" : doCmd;
        }
        string man = $"man -P cat {nome} 2>/dev/null || bash -c 'help {nome}' 2>/dev/null";
        if (texto.Trim() == "" && (OperatingSystem.IsWindows() ? Linguagens.Onde(raiz, "wsl") is not null : true))
            texto = (await (OperatingSystem.IsWindows() ? LerAsync("wsl", ["-e", "sh", "-c", man], fora, cancelado) : LerAsync("sh", ["-c", man], fora, cancelado))).Texto;
        texto = Negrito().Replace(texto, "").ReplaceLineEndings("\n").Trim();
        if (texto == "")
            return new(false, $"não achei ajuda de {nome} neste computador{(parecidos == "" ? "" : ". Parecidos: " + parecidos)}");
        if (filtro.Trim() != "")
        {
            string[] linhas = texto.Split('\n');
            var ficam = Enumerable.Range(0, linhas.Length).Where(i => linhas[i].Contains(filtro.Trim(), StringComparison.OrdinalIgnoreCase)).SelectMany(i => Enumerable.Range(i, 5)).Where(i => i < linhas.Length).Distinct();
            texto = string.Join('\n', ficam.Select(i => linhas[i]));
            if (texto == "")
                return new(false, $"a ajuda de {nome} não fala de \"{filtro.Trim()}\"");
        }
        return new(true, texto.Length > LetrasDaAjuda ? texto[..LetrasDaAjuda] + "\n(… use o filtro para ver o resto)" : texto);
    }

    /// <summary>O guia curto de uma tecnologia; com o nome errado, diz quais há.</summary>
    public static ResultadoDaAcao VerGuia(string nome)
    {
        using var recurso = new StreamReader(typeof(ScriptsDoProjeto).Assembly.GetManifestResourceStream("Guias.txt")!);
        var guias = recurso.ReadToEnd().ReplaceLineEndings("\n").Split("### ", StringSplitOptions.RemoveEmptyEntries).ToDictionary(g => g[..g.IndexOf('\n')].Trim(), g => g[(g.IndexOf('\n') + 1)..].Trim());
        // "ASP.NET (API em C#)" e "postgres" também servem; entre asp e aspnet, vale o nome mais comprido
        string pedido = string.Concat(nome.ToLowerInvariant().Replace("#", "sharp").Replace("+", "p").Where(char.IsLetter));
        string? chave = guias.Keys.OrderByDescending(k => k.Length).FirstOrDefault(pedido.StartsWith) ?? (pedido.Length > 2 ? guias.Keys.FirstOrDefault(k => k.StartsWith(pedido)) : null);
        return chave is not null && guias[chave] is var guia ? new(true, guia) : new(false, "os guias são: " + string.Join(", ", guias.Keys));
    }

    private static async Task<(int Codigo, string Texto)> LerAsync(string programa, string[] argumentos, string pasta, CancellationToken cancelado, string? entrada = null)
    {
        var inicio = new ProcessStartInfo(programa, argumentos)
        {
            WorkingDirectory = pasta, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        using var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        Task<string> saida = processo.StandardOutput.ReadToEndAsync(cancelado), erro = processo.StandardError.ReadToEndAsync(cancelado);
        try
        {
            try
            {
                if (entrada is not null)
                    await processo.StandardInput.WriteAsync(entrada).WaitAsync(Prazo, cancelado);
                processo.StandardInput.Close();
            }
            catch (IOException)
            {
                // terminou sem ler tudo: achou o erro logo no começo
            }
            await processo.WaitForExitAsync(cancelado).WaitAsync(Prazo, cancelado);
            return (processo.ExitCode, await saida + await erro);
        }
        catch (TimeoutException)
        {
            return (-1, "demorou demais e foi encerrado");
        }
        finally
        {
            await Processos.EncerrarAsync(processo);
        }
    }
}
