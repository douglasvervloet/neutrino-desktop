using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace JuniorN;

/// <summary>Roda uma cópia de um programa de console, em qualquer linguagem reconhecida, com os argumentos, o que seria digitado e os arquivos de cada caso, e compara o que saiu.</summary>
public sealed partial class Projeto
{
    private const int MaximoDeCasos = 12, LetrasLidas = 200_000, MaiorParaCopiar = 20 << 20;
    private static readonly TimeSpan TempoDoCaso = TimeSpan.FromSeconds(15);

    /// <summary>"Esperado" e "Codigo" vazios não são comparados; um programa que quebra sempre é defeito.</summary>
    private sealed record Caso(string[]? Argumentos, string? Entrada, ArquivoDoCaso[]? Arquivos, string? Esperado, int? Codigo);
    private sealed record ArquivoDoCaso(string? Nome, string? Conteudo);

    [GeneratedRegex(@"<OutputType>\s*Exe\s*</OutputType>", RegexOptions.IgnoreCase)]
    private static partial Regex ProgramaDeConsole();

    // Como cada linguagem conta que o programa quebrou, em vez de terminar por conta própria
    [GeneratedRegex(@"Unhandled exception|^Traceback \(most recent call last\)|^Exception in thread|^Node\.js v\d|^panic: |panicked at |Segmentation fault|^PHP Fatal error|^Fatal error: |\(\w*Error\)$", RegexOptions.Multiline)]
    private static partial Regex Quebrou();

    private static async Task<ResultadoDaAcao> RodarCasosAsync(PastaDeProjeto pasta, AcaoNoProjeto acao, CancellationToken cancelado)
    {
        if (!pasta.Abrir)
            return new(false, "a opção Abrir está desligada");
        string? doNet = null;
        JuniorN.ProgramaDeConsole.Jeito? jeito = null;
        if (Tipo(pasta.Caminho) == "console" && (doNet = ConsoleDoNet(pasta.Caminho)) is null)
            jeito = JuniorN.ProgramaDeConsole.Achar(pasta.Caminho, Arquivos(new DirectoryInfo(pasta.Caminho)));
        if (doNet is null && jeito is null)
            return new(false, Tipo(pasta.Caminho) == "api" ? "este projeto é um servidor, e não um programa de console: use chamar_api" : Linguagens.Achar(pasta.Caminho) is "PowerShell" or "bash" or "bat" ? "scripts não são executados aqui, porque mexeriam no computador da pessoa: confira o texto com conferir, releia a lógica e termine" : "não achei um programa de console para rodar: só serve para os que começam num arquivo da pasta do projeto e escrevem no terminal");
        Caso[] casos;
        try
        {
            casos = JsonSerializer.Deserialize<Caso[]>(acao.Texto, JsonSerializerOptions.Web) ?? [];
        }
        catch (JsonException)
        {
            return new(false, "os casos não estão no formato certo");
        }
        if (casos.Length is 0 or > MaximoDeCasos)
            return new(false, $"mande de 1 a {MaximoDeCasos} casos");
        if (casos.SelectMany(c => c.Arquivos ?? []).FirstOrDefault(a => !NomeSimples(a.Nome)) is { } ruim)
            return new(false, $"\"{ruim.Nome}\" não serve: use só o nome do arquivo, sem pasta");

        string copia = Path.Combine(Testes, acao.Pedido + "-console");
        try
        {
            ApagarTeste(copia);
            string pronto = Path.Combine(copia, "pronto"), montar = "dotnet build --nologo -v q -o pronto", ondeMontar = copia;
            bool certo = true;
            var tudo = new StringBuilder();
            if (doNet is not null)
                TesteDeUso.MontarInteiro(copia, doNet, Arquivos(new DirectoryInfo(pasta.Caminho)).Where(a => a.Extension == (doNet.EndsWith(".vbproj") ? ".vb" : ".cs")).Select(a => a.FullName));
            else
            {
                (montar, ondeMontar) = (jeito!.Montar, pronto);
                foreach (string grande in CopiarFontes(pasta.Caminho, pronto))
                    tudo.AppendLine($"({grande} tem mais de {MaiorParaCopiar >> 20} MB e não foi para a cópia)");
            }
            if (montar != "")
            {
                var (compilou, demorou, texto) = await RodarAsync(ondeMontar, montar, PrazoDoComando, cancelado);
                if (compilou != 0 || demorou)
                    return new(false, "O programa não compila:\n" + SaidaDoComando.Resumir(texto, onde => LinhaDoErro(ondeMontar, onde)));
            }
            for (int i = 0; i < casos.Length; i++)
            {
                string lugar = Path.Combine(copia, $"caso{i + 1}");
                Copiar(new DirectoryInfo(pronto), lugar);
                foreach (var arquivo in casos[i].Arquivos ?? [])
                    await File.WriteAllTextAsync(Path.Combine(lugar, arquivo.Nome!), arquivo.Conteudo ?? "", cancelado);
                var (ok, relato) = await RodarCasoAsync(casos[i], lugar, pasta.Caminho, jeito, cancelado);
                certo &= ok;
                tudo.Append(casos.Length == 1 ? "" : $"Caso {i + 1}, argumentos [{string.Join(", ", casos[i].Argumentos ?? [])}]:\n").AppendLine(relato);
            }
            string saida = tudo.ToString().TrimEnd();
            return new(certo, saida.Length > LetrasDaSaida ? saida[..LetrasDaSaida] + "\n(…)" : saida);
        }
        finally
        {
            ApagarTeste(copia);
        }
    }

    // Sem os dados da pessoa; devolve os arquivos grandes, que ficaram de fora
    private static List<string> CopiarFontes(string raiz, string para)
    {
        List<string> grandes = [];
        foreach (var arquivo in Arquivos(new DirectoryInfo(raiz)).Where(a => !PaginaDoProjeto.DeDados(a.Extension)))
        {
            string nome = Path.GetRelativePath(raiz, arquivo.FullName), destino = Path.Combine(para, nome);
            if (arquivo.Length > MaiorParaCopiar)
            {
                grandes.Add(nome);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            arquivo.CopyTo(destino, overwrite: true);
        }
        return grandes;
    }

    private static async Task<(bool Ok, string Relato)> RodarCasoAsync(Caso caso, string lugar, string raiz, JuniorN.ProgramaDeConsole.Jeito? jeito, CancellationToken cancelado)
    {
        string programa = jeito?.Programa ?? "dotnet", montado = Path.Combine(lugar, programa);
        var inicio = new ProcessStartInfo(File.Exists(montado) ? montado : programa, [.. jeito?.Antes ?? [Path.Combine(lugar, "Teste.dll")], .. caso.Argumentos ?? []])
        {
            WorkingDirectory = lugar, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            // Um byte por letra, para decidir o alfabeto só depois de ler
            StandardOutputEncoding = Encoding.Latin1, StandardErrorEncoding = Encoding.Latin1, StandardInputEncoding = jeito is null ? DoConsole : new UTF8Encoding(false),
        };
        inicio.Environment["PYTHONIOENCODING"] = "utf-8";
        inicio.Environment["NODE_PATH"] = Path.Combine(raiz, "node_modules");
        using var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        bool demorou = false;
        Task<string> saida = LerAsync(processo.StandardOutput), erro = LerAsync(processo.StandardError);
        try
        {
            try
            {
                await processo.StandardInput.WriteAsync(caso.Entrada ?? "").WaitAsync(TempoDoCaso, cancelado);
                processo.StandardInput.Close();
            }
            catch (IOException)
            {
                // terminou sem ler tudo
            }
            await processo.WaitForExitAsync(cancelado).WaitAsync(TempoDoCaso, cancelado);
        }
        catch (TimeoutException)
        {
            demorou = true;
        }
        finally
        {
            await Processos.EncerrarAsync(processo);
        }
        string escrito = Linhas(Decifrar(await saida)), quebrou = Linhas(Decifrar(await erro));
        string relato = $"código {(demorou ? "nenhum" : processo.ExitCode)}, escreveu:\n{(escrito == "" ? "(nada)" : escrito)}{(quebrou == "" ? "" : "\nna saída de erro:\n" + quebrou)}".Replace(lugar + Path.DirectorySeparatorChar, "");
        List<string> defeitos = [];
        if (demorou)
            defeitos.Add($"não terminou em {TempoDoCaso.TotalSeconds:0} segundos: ele espera mais alguma coisa digitada ou ficou girando");
        else if (Quebrou().IsMatch(quebrou))
            defeitos.Add("o programa quebrou");
        else if (caso.Codigo is { } codigo && codigo != processo.ExitCode)
            defeitos.Add($"o código devia ser {codigo}, e foi {processo.ExitCode}");
        if (!demorou && caso.Esperado is { } esperado && Diferenca(Linhas(esperado), escrito) is { } diferenca)
            defeitos.Add(diferenca);
        return (defeitos.Count == 0, defeitos.Count == 0 ? relato : $"ERRADO: {string.Join("; ", defeitos)}\n{relato}");
    }

    private static string? Diferenca(string esperado, string saiu)
    {
        string[] e = esperado.Split('\n'), s = saiu.Split('\n');
        for (int i = 0; i < Math.Max(e.Length, s.Length); i++)
            if (e.ElementAtOrDefault(i) != s.ElementAtOrDefault(i))
                return $"na linha {i + 1} esperava \"{e.ElementAtOrDefault(i) ?? "(fim)"}\", e saiu \"{s.ElementAtOrDefault(i) ?? "(fim)"}\"";
        return null;
    }

    // Espaços no fim da linha e linhas vazias no fim não são diferença
    private static string Linhas(string texto) => string.Join('\n', texto.ReplaceLineEndings("\n").Split('\n').Select(l => l.TrimEnd())).TrimEnd();

    private static bool NomeSimples(string? nome) => nome is { Length: > 0 } && nome != "." && nome != ".." && Path.GetFileName(nome) == nome && nome.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    // Um programa que escreve sem parar não pode encher a memória
    private static async Task<string> LerAsync(StreamReader leitor)
    {
        var texto = new StringBuilder();
        var pedaco = new char[4096];
        for (int n; (n = await leitor.ReadAsync(pedaco)) > 0;)
            if (texto.Length < LetrasLidas)
                texto.Append(pedaco, 0, n);
        return texto.ToString();
    }

    // No Windows, o console usa o alfabeto antigo do país quando o programa não pede UTF-8
    private static Encoding DoConsole { get; } = OperatingSystem.IsWindows() ? CodePagesEncodingProvider.Instance.GetEncoding((int)GetOEMCP()) ?? new UTF8Encoding(false) : new UTF8Encoding(false);

    [DllImport("kernel32.dll")] private static extern uint GetOEMCP();

    private static string Decifrar(string lido)
    {
        byte[] bytes = Encoding.Latin1.GetBytes(lido);
        try
        {
            return Utf8.GetString(bytes).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return DoConsole.GetString(bytes);
        }
    }
}
