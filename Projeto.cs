using System.Collections.Concurrent;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>Uma pasta que a pessoa escolheu para o modelo programar e o comando que confere o resultado.</summary>
public sealed class PastaDeProjeto
{
    public string Caminho { get; set; } = "";
    public string Comando { get; set; } = "";

    /// <summary>Rodar o comando quando o modelo terminar; desligado, ele só grava os arquivos.</summary>
    public bool Conferir { get; set; } = true;
}

/// <summary>O que o modelo pediu: a pasta, o pedido da conversa a que pertence (para desfazer) e os dados da ferramenta.</summary>
public sealed record AcaoNoProjeto(string Pasta, string Pedido, string Caminho = "", string Texto = "", string Antigo = "", int Linha = 1);

/// <summary>"Mudancas" só vem quando se pede para ver o que mudou.</summary>
public sealed record ResultadoDaAcao(bool Ok, string Texto, IReadOnlyList<ArquivoMudado>? Mudancas = null);

/// <summary>Um arquivo antes do pedido e agora; vazio quando não existe ou não é texto.</summary>
public sealed record ArquivoMudado(string Caminho, bool Novo, string Antes, string Agora);

/// <summary>
/// As ferramentas do modelo para programar. Só mexe nas pastas que a pessoa escolheu, guarda uma cópia antes de mudar
/// e roda apenas o comando que está na configuração da pasta, nunca um escrito pelo modelo.
/// </summary>
public sealed partial class Projeto(Configuracao config)
{
    private const int MaximoDeArquivos = 5000, ArquivosPorNome = 120, AchadosPorBusca = 40, MaiorNaBusca = 1 << 20, LinhasPorLeitura = 400, LetrasPorLeitura = 16000, LetrasDaSaida = 6000;
    private static readonly TimeSpan PrazoDoComando = TimeSpan.FromMinutes(3);
    private static readonly string[] Ignoradas = [".git", ".vs", ".idea", ".venv", "venv", "node_modules", "bin", "obj", "__pycache__", "dist", "target"];
    private static readonly UTF8Encoding Utf8 = new(false, throwOnInvalidBytes: true);
    private static readonly StringComparison Comparacao = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    private static string Copias => Path.Combine(Configuracao.Pasta, "copias");

    /// <summary>O que foi feito com um arquivo num pedido: se não existia antes e como ficou.</summary>
    private sealed record Mudanca(bool Novo, string Depois);

    [GeneratedRegex("^[A-Za-z0-9_-]{1,100}$")]
    private static partial Regex PedidoValido();

    // ---------- as pastas ----------

    public PastaDeProjeto Incluir(string caminho)
    {
        caminho = Path.TrimEndingDirectorySeparator(Path.GetFullPath(caminho));
        var pasta = Achar(caminho);
        if (pasta is null)
            config.Pastas.Insert(0, pasta = new PastaDeProjeto { Caminho = caminho, Comando = Sugerir(caminho) });
        config.Salvar();
        return pasta;
    }

    public PastaDeProjeto? Achar(string caminho) => config.Pastas.Find(p => p.Caminho.Equals(caminho, Comparacao));

    public bool MudarConferencia(PastaDeProjeto escolha)
    {
        if (Achar(escolha.Caminho) is not { } pasta)
            return false;
        (pasta.Comando, pasta.Conferir) = (escolha.Comando.Trim(), escolha.Conferir);
        config.Salvar();
        return true;
    }

    /// <summary>O comando de costume para o tipo de projeto; vazio quando não dá para saber.</summary>
    private static string Sugerir(string pasta)
    {
        bool tem(string padrao) => Directory.EnumerateFiles(pasta, padrao).Any();
        if (tem("*.sln") || tem("*.slnx") || tem("*.csproj"))
            return Directory.EnumerateFiles(pasta, "*Test*.csproj", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 3, IgnoreInaccessible = true }).Any() ? "dotnet test" : "dotnet build";
        if (tem("Cargo.toml"))
            return "cargo test";
        if (tem("package.json"))
            return "npm test";
        string python = OperatingSystem.IsWindows() ? "python" : "python3";
        return tem("test_*.py") ? $"{python} -m unittest" : tem("*.py") ? $"{python} -m compileall -q ." : "";
    }

    // ---------- as ferramentas ----------

    public async Task<ResultadoDaAcao> FazerAsync(string nome, AcaoNoProjeto acao, CancellationToken cancelado)
    {
        if (Achar(acao.Pasta) is not { } pasta || !Directory.Exists(pasta.Caminho))
            return new(false, "A pasta não foi escolhida ou não existe mais");
        if (!PedidoValido().IsMatch(acao.Pedido))
            return new(false, "pedido inválido");
        try
        {
            return nome switch
            {
                "listar" => Listar(pasta.Caminho, acao.Caminho),
                "buscar" => await Task.Run(() => Buscar(pasta.Caminho, acao.Caminho, acao.Texto, cancelado), cancelado),
                "ler" => Ler(Resolver(pasta.Caminho, acao.Caminho), acao.Linha),
                "escrever" => Escrever(pasta.Caminho, acao, acao.Texto),
                "trocar" => Trocar(pasta.Caminho, acao),
                "conferir" => await ConferirAsync(pasta, cancelado),
                "mudancas" => VerMudancas(pasta.Caminho, acao.Pedido),
                "manter" => Manter(acao.Pedido, acao.Caminho),
                "desfazer" => Desfazer(pasta.Caminho, acao.Pedido, acao.Caminho),
                _ => new(false, "ferramenta desconhecida"),
            };
        }
        catch (DecoderFallbackException)
        {
            return new(false, "não é um arquivo de texto em UTF-8");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.ComponentModel.Win32Exception)
        {
            return new(false, e.Message);
        }
    }

    /// <summary>Os arquivos da pasta e das de dentro, sem entrar nas ignoradas nem em atalhos.</summary>
    private static IEnumerable<FileInfo> Arquivos(DirectoryInfo pasta)
    {
        foreach (var arquivo in pasta.EnumerateFiles().OrderBy(a => a.Name))
            yield return arquivo;
        foreach (var dentro in pasta.EnumerateDirectories().OrderBy(d => d.Name))
        {
            if (dentro.LinkTarget is not null || Ignoradas.Contains(dentro.Name.ToLowerInvariant()))
                continue;
            foreach (var arquivo in Arquivos(dentro))
                yield return arquivo;
        }
    }

    // Projeto grande: em vez de milhares de nomes, as pastas e quantos arquivos há em cada uma
    private static ResultadoDaAcao Listar(string raiz, string caminho)
    {
        string pasta = caminho is "" or "." ? raiz : Resolver(raiz, caminho);
        if (!Directory.Exists(pasta))
            return new(false, "a pasta não existe");
        var achados = Arquivos(new DirectoryInfo(pasta)).Take(MaximoDeArquivos + 1).ToList();
        if (achados.Count == 0)
            return new(true, "(pasta vazia)");
        if (achados.Count <= ArquivosPorNome)
            return new(true, string.Join('\n', achados.Select(a => $"{Relativo(raiz, a.FullName)} ({a.Length} bytes)")));
        var linhas = achados.GroupBy(a => a.DirectoryName!)
            .Select(g => g.Key == pasta ? string.Join('\n', g.Take(ArquivosPorNome).Select(a => Relativo(raiz, a.FullName))) : $"{Relativo(raiz, g.Key)}/ ({g.Count()} arquivos)").Take(ArquivosPorNome);
        return new(true, string.Join('\n', linhas) + "\n(projeto grande: use buscar, ou listar com o caminho de uma pasta)");
    }

    private static ResultadoDaAcao Buscar(string raiz, string caminho, string procura, CancellationToken cancelado)
    {
        procura = procura.Trim();
        if (procura.Length < 2)
            return new(false, "a busca precisa de 2 letras ou mais");
        string pasta = caminho is "" or "." ? raiz : Resolver(raiz, caminho);
        IEnumerable<FileInfo> arquivos = File.Exists(pasta) ? [new FileInfo(pasta)] : Directory.Exists(pasta) ? Arquivos(new DirectoryInfo(pasta)) : [];
        var achados = new List<string>();
        int total = 0;
        foreach (var arquivo in arquivos.Where(a => a.Length is > 0 and < MaiorNaBusca).Take(MaximoDeArquivos))
        {
            cancelado.ThrowIfCancellationRequested();
            byte[] dados;
            try
            {
                dados = File.ReadAllBytes(arquivo.FullName);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                continue;   // aberto por outro programa
            }
            if (dados.AsSpan(0, Math.Min(dados.Length, 4096)).Contains((byte)0))
                continue;   // não é texto
            string[] linhas = Encoding.UTF8.GetString(dados).Split('\n');
            for (int i = 0; i < linhas.Length; i++)
            {
                int onde = linhas[i].IndexOf(procura, StringComparison.OrdinalIgnoreCase);
                if (onde < 0 || ++total > AchadosPorBusca)
                    continue;
                int de = Math.Max(0, onde - 80);
                achados.Add($"{Relativo(raiz, arquivo.FullName)}:{i + 1}: {linhas[i].Substring(de, Math.Min(200, linhas[i].Length - de)).Trim()}");
            }
        }
        if (total == 0)
            return new(true, "nada encontrado");
        return new(true, string.Join('\n', achados) + (total > AchadosPorBusca ? $"\n(mais {total - AchadosPorBusca}; procure algo mais específico)" : ""));
    }

    private static ResultadoDaAcao Ler(string arquivo, int linha)
    {
        if (!File.Exists(arquivo))
            return new(false, "o arquivo não existe");
        string[] linhas = LerTexto(arquivo).Split('\n');
        int inicio = Math.Clamp(linha, 1, linhas.Length) - 1, fim = inicio;
        var texto = new StringBuilder();
        while (fim < linhas.Length && fim - inicio < LinhasPorLeitura && (texto.Length == 0 || texto.Length + linhas[fim].Length < LetrasPorLeitura))
            texto.Append(linhas[fim++]).Append('\n');
        if (texto.Length > LetrasPorLeitura)
            return new(false, "a linha é comprida demais para ler");
        return new(true, inicio == 0 && fim == linhas.Length ? texto.ToString() : $"{texto}\n(linhas {inicio + 1} a {fim} de {linhas.Length})");
    }

    // "Arquivo.cs(60,16): error", "arquivo.py:60:" e 'File "arquivo.py", line 60'
    [GeneratedRegex("""^\s*(?:File ")?(?<arquivo>[\w .\\/-]+\.\w+)(?:\(|:|", line )(?<linha>\d+)(?!.*\bwarning\b)""", RegexOptions.Multiline)]
    private static partial Regex LugarDoErro();

    // As linhas em volta do primeiro erro: só com o número da linha, o modelo regravava o arquivo com a mesma chave sobrando
    private static string TrechoDoErro(string raiz, string saida)
    {
        foreach (Match lugar in LugarDoErro().Matches(saida))
        {
            try
            {
                string arquivo = Resolver(raiz, lugar.Groups["arquivo"].Value);
                if (!File.Exists(arquivo) || !int.TryParse(lugar.Groups["linha"].Value, out int linha))
                    continue;
                string[] linhas = LerTexto(arquivo).Split('\n');
                int de = Math.Max(1, linha - 15), ate = Math.Min(linhas.Length, linha + 3);
                if (de > ate)
                    continue;
                var trecho = Enumerable.Range(de, ate - de + 1).Select(n => $"{n}{(n == linha ? " >" : "  ")} {linhas[n - 1]}");
                string texto = string.Join('\n', trecho);
                return $"\n\nEm volta do primeiro erro, {Relativo(raiz, arquivo)}:\n{texto[..Math.Min(texto.Length, 2000)]}";
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
            {
                // não é um arquivo de texto do projeto: tenta o próximo
            }
        }
        return "";
    }

    private static ResultadoDaAcao Trocar(string raiz, AcaoNoProjeto acao)
    {
        string arquivo = Resolver(raiz, acao.Caminho);
        if (!File.Exists(arquivo))
            return new(false, "o arquivo não existe");
        string texto = LerTexto(arquivo), antigo = acao.Antigo.ReplaceLineEndings("\n");
        int onde = antigo == "" ? -1 : texto.IndexOf(antigo, StringComparison.Ordinal);
        if (onde < 0)
            return new(false, "o trecho antigo não está no arquivo; leia de novo e copie exatamente");
        if (texto.IndexOf(antigo, onde + 1, StringComparison.Ordinal) >= 0)
            return new(false, "o trecho antigo aparece mais de uma vez; mande um trecho maior");
        return Escrever(raiz, acao, texto[..onde] + acao.Texto.ReplaceLineEndings("\n") + texto[(onde + antigo.Length)..]);
    }

    // Mantém o fim de linha e a marca de UTF-8 que o arquivo já tinha
    private static ResultadoDaAcao Escrever(string raiz, AcaoNoProjeto acao, string texto)
    {
        string arquivo = Resolver(raiz, acao.Caminho);
        bool existe = File.Exists(arquivo), marca = false;
        texto = texto.ReplaceLineEndings("\n");
        if (existe)
        {
            byte[] antes = File.ReadAllBytes(arquivo);
            marca = antes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
            if (Utf8.GetString(antes).Contains("\r\n"))
                texto = texto.Replace("\n", "\r\n");
        }
        byte[] depois = [.. marca ? Encoding.UTF8.Preamble.ToArray() : [], .. Utf8.GetBytes(texto)];
        Guardar(raiz, acao.Pedido, arquivo, existe, depois);
        Directory.CreateDirectory(Path.GetDirectoryName(arquivo)!);
        File.WriteAllBytes(arquivo, depois);
        return new(true, "gravado");
    }

    private static string LerTexto(string arquivo) => Utf8.GetString(File.ReadAllBytes(arquivo)).TrimStart('\uFEFF').ReplaceLineEndings("\n");

    private static string Relativo(string raiz, string arquivo) => Path.GetRelativePath(raiz, arquivo).Replace('\\', '/');

    /// <summary>O caminho completo, se ficar mesmo dentro da pasta: nem por "..", nem por atalho, nem dentro do .git.</summary>
    private static string Resolver(string raiz, string caminho)
    {
        string alvo = Path.GetFullPath(Path.Combine(raiz, caminho));
        if (!alvo.StartsWith(raiz + Path.DirectorySeparatorChar, Comparacao))
            throw new ArgumentException("o caminho sai da pasta do projeto");
        string dentro = alvo[(raiz.Length + 1)..];
        if (dentro.Contains(':') || dentro.Split(Path.DirectorySeparatorChar).Any(p => p.TrimEnd(' ', '.').Equals(".git", StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("esse caminho não pode ser usado");
        for (string passo = alvo; passo.Length > raiz.Length; passo = Path.GetDirectoryName(passo)!)
        {
            if (new FileInfo(passo).LinkTarget is not null)
                throw new ArgumentException("o caminho passa por um atalho para fora");
        }
        return alvo;
    }

    // ---------- desfazer ----------

    private static string Resumo(byte[] conteudo) => Convert.ToHexStringLower(SHA256.HashData(conteudo));

    private static Dictionary<string, Mudanca> LerMudancas(string copia)
    {
        string lista = Path.Combine(copia, "mudancas.json");
        return File.Exists(lista) ? JsonSerializer.Deserialize<Dictionary<string, Mudanca>>(File.ReadAllText(lista))! : [];
    }

    // A cópia é a de antes do pedido: só a primeira mudança em cada arquivo guarda o original
    private static void Guardar(string raiz, string pedido, string arquivo, bool existe, byte[] depois)
    {
        string copia = Path.Combine(Copias, pedido), relativo = Relativo(raiz, arquivo);
        var mudancas = LerMudancas(copia);
        bool primeira = !mudancas.TryGetValue(relativo, out var anterior);
        if (primeira && existe)
        {
            string guardado = Path.Combine(copia, "antes", relativo);
            Directory.CreateDirectory(Path.GetDirectoryName(guardado)!);
            File.Copy(arquivo, guardado, overwrite: true);
        }
        Directory.CreateDirectory(copia);
        mudancas[relativo] = new(primeira ? !existe : anterior!.Novo, Resumo(depois));
        Configuracao.Gravar(Path.Combine(copia, "mudancas.json"), JsonSerializer.Serialize(mudancas));
    }

    private static ResultadoDaAcao VerMudancas(string raiz, string pedido)
    {
        string copia = Path.Combine(Copias, pedido);
        return new(true, "", [.. LerMudancas(copia).Select(m =>
            new ArquivoMudado(m.Key, m.Value.Novo, TextoOuVazio(Path.Combine(copia, "antes", m.Key)), TextoOuVazio(Resolver(raiz, m.Key))))]);

        static string TextoOuVazio(string arquivo) => File.Exists(arquivo) ? LerTexto(arquivo) : "";
    }

    // A mudança fica: não há mais o que desfazer nesse arquivo
    private static ResultadoDaAcao Manter(string pedido, string caminho)
    {
        string copia = Path.Combine(Copias, pedido);
        var mudancas = LerMudancas(copia);
        if (!mudancas.Remove(caminho))
            return new(false, "Não há mudança nesse arquivo");
        GravarMudancas(copia, mudancas);
        return new(true, "");
    }

    private static void GravarMudancas(string copia, Dictionary<string, Mudanca> mudancas)
    {
        if (mudancas.Count == 0)
            Directory.Delete(copia, recursive: true);
        else
            Configuracao.Gravar(Path.Combine(copia, "mudancas.json"), JsonSerializer.Serialize(mudancas));
    }

    // Sem caminho, desfaz todos. O que a pessoa mudou depois não é desfeito
    private static ResultadoDaAcao Desfazer(string raiz, string pedido, string caminho)
    {
        string copia = Path.Combine(Copias, pedido);
        var mudancas = LerMudancas(copia);
        var escolhidas = mudancas.Where(m => caminho == "" || m.Key == caminho).ToList();
        if (escolhidas.Count == 0)
            return new(false, "Não há o que desfazer");
        var mantidos = new List<string>();
        foreach (var (relativo, mudanca) in escolhidas)
        {
            string arquivo = Resolver(raiz, relativo);
            if (!File.Exists(arquivo) || Resumo(File.ReadAllBytes(arquivo)) != mudanca.Depois)
            {
                mantidos.Add(relativo);
                continue;
            }
            if (mudanca.Novo)
                File.Delete(arquivo);
            else
                File.Copy(Path.Combine(copia, "antes", relativo), arquivo, overwrite: true);
            mudancas.Remove(relativo);
        }
        GravarMudancas(copia, mudancas);
        return new(mantidos.Count < escolhidas.Count, mantidos.Count > 0 ? $"Mudou depois e ficou como está: {string.Join(", ", mantidos)}" : "");
    }

    // ---------- conferir ----------

    private async Task<ResultadoDaAcao> ConferirAsync(PastaDeProjeto pasta, CancellationToken cancelado)
    {
        if (pasta.Comando == "" || !pasta.Conferir)
            return new(false, "a conferência está desligada");
        var inicio = new ProcessStartInfo(OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh")
        {
            WorkingDirectory = pasta.Caminho,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        if (OperatingSystem.IsWindows())
            inicio.Arguments = $"/d /s /c \"chcp 65001 >nul & {pasta.Comando}\"";
        else
        {
            inicio.ArgumentList.Add("-c");
            inicio.ArgumentList.Add(pasta.Comando);
        }
        // O .NET deixa compiladores abertos para a próxima vez, e eles segurariam a saída
        (inicio.Environment["MSBUILDDISABLENODEREUSE"], inicio.Environment["UseSharedCompilation"], inicio.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"]) = ("1", "false", "0");
        inicio.Environment["PYTHONIOENCODING"] = "utf-8";

        using var processo = Process.Start(inicio)!;
        var saida = new ConcurrentQueue<string>();
        processo.OutputDataReceived += (_, l) => Anotar(l.Data);
        processo.ErrorDataReceived += (_, l) => Anotar(l.Data);
        processo.BeginOutputReadLine();
        processo.BeginErrorReadLine();
        processo.StandardInput.Close();
        var tempo = Stopwatch.StartNew();
        try
        {
            while (!processo.HasExited && tempo.Elapsed < PrazoDoComando)
                await Task.Delay(100, cancelado);
        }
        finally
        {
            if (!processo.HasExited)
                processo.Kill(entireProcessTree: true);
        }
        bool venceu = tempo.Elapsed >= PrazoDoComando;
        await Task.Delay(300, CancellationToken.None);   // as últimas linhas chegam logo depois do fim
        string raiz = Path.TrimEndingDirectorySeparator(pasta.Caminho) + Path.DirectorySeparatorChar;
        string texto = string.Join('\n', saida.Distinct()).Replace(raiz, "", Comparacao);
        string trecho = processo.ExitCode == 0 ? "" : TrechoDoErro(pasta.Caminho, texto);
        if (texto.Length > LetrasDaSaida)
            texto = $"{texto[..(LetrasDaSaida / 2)]}\n(…)\n{texto[^(LetrasDaSaida / 2)..]}";
        texto += trecho;
        return new(!venceu && processo.ExitCode == 0, venceu ? $"{texto}\nO comando passou de 3 minutos e foi encerrado" : texto == "" ? $"saída {processo.ExitCode}" : texto);

        void Anotar(string? linha)
        {
            if (!string.IsNullOrWhiteSpace(linha))
                saida.Enqueue(linha.TrimEnd());
        }
    }
}
