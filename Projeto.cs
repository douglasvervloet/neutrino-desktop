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

public sealed record ResultadoDaAcao(bool Ok, string Texto);

/// <summary>
/// As ferramentas do modelo para programar. Só mexe nas pastas que a pessoa escolheu, guarda uma cópia antes de mudar
/// e roda apenas o comando que está na configuração da pasta, nunca um escrito pelo modelo.
/// </summary>
public sealed partial class Projeto(Configuracao config)
{
    private const int MaximoDeArquivos = 300, LinhasPorLeitura = 400, LetrasPorLeitura = 16000, LetrasDaSaida = 6000;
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
                "listar" => Listar(pasta.Caminho),
                "ler" => Ler(Resolver(pasta.Caminho, acao.Caminho), acao.Linha),
                "escrever" => Escrever(pasta.Caminho, acao, acao.Texto),
                "trocar" => Trocar(pasta.Caminho, acao),
                "conferir" => await ConferirAsync(pasta, cancelado),
                "desfazer" => Desfazer(pasta.Caminho, acao.Pedido),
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

    private static ResultadoDaAcao Listar(string raiz)
    {
        var achados = new List<string>();
        Percorrer(raiz);
        string lista = string.Join('\n', achados);
        return new(true, achados.Count == 0 ? "(pasta vazia)" : achados.Count >= MaximoDeArquivos ? lista + "\n(há mais arquivos)" : lista);

        void Percorrer(string pasta)
        {
            foreach (var arquivo in new DirectoryInfo(pasta).EnumerateFiles().OrderBy(a => a.Name))
            {
                if (achados.Count >= MaximoDeArquivos)
                    return;
                achados.Add($"{Relativo(raiz, arquivo.FullName)} ({arquivo.Length} bytes)");
            }
            foreach (var dentro in new DirectoryInfo(pasta).EnumerateDirectories().OrderBy(d => d.Name))
            {
                if (dentro.LinkTarget is null && !Ignoradas.Contains(dentro.Name.ToLowerInvariant()))
                    Percorrer(dentro.FullName);
            }
        }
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

    // O que a pessoa mudou depois não é desfeito
    private static ResultadoDaAcao Desfazer(string raiz, string pedido)
    {
        string copia = Path.Combine(Copias, pedido);
        var mudancas = LerMudancas(copia);
        if (mudancas.Count == 0)
            return new(false, "Não há o que desfazer");
        var mantidos = new List<string>();
        foreach (var (relativo, mudanca) in mudancas)
        {
            string arquivo = Resolver(raiz, relativo);
            if (!File.Exists(arquivo) || Resumo(File.ReadAllBytes(arquivo)) != mudanca.Depois)
                mantidos.Add(relativo);
            else if (mudanca.Novo)
                File.Delete(arquivo);
            else
                File.Copy(Path.Combine(copia, "antes", relativo), arquivo, overwrite: true);
        }
        if (mantidos.Count > 0)
            return new(true, $"Mudou depois e ficou como está: {string.Join(", ", mantidos)}");
        Directory.Delete(copia, recursive: true);
        return new(true, "");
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
        string texto = string.Join('\n', saida.Distinct());
        if (texto.Length > LetrasDaSaida)
            texto = $"{texto[..(LetrasDaSaida / 2)]}\n(…)\n{texto[^(LetrasDaSaida / 2)..]}";
        return new(!venceu && processo.ExitCode == 0, venceu ? $"{texto}\nO comando passou de 3 minutos e foi encerrado" : texto == "" ? $"saída {processo.ExitCode}" : texto);

        void Anotar(string? linha)
        {
            if (!string.IsNullOrWhiteSpace(linha))
                saida.Enqueue(linha.TrimEnd());
        }
    }
}
