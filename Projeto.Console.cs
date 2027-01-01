using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>Roda uma cópia de um programa de console (.NET) com os argumentos, o que seria digitado e os arquivos de cada caso, e compara o que saiu.</summary>
public sealed partial class Projeto
{
    private const int MaximoDeCasos = 12, LetrasLidas = 200_000;
    private static readonly TimeSpan TempoDoCaso = TimeSpan.FromSeconds(15);

    /// <summary>"Esperado" e "Codigo" vazios não são comparados; um programa que quebra sempre é defeito.</summary>
    private sealed record Caso(string[]? Argumentos, string? Entrada, ArquivoDoCaso[]? Arquivos, string? Esperado, int? Codigo);
    private sealed record ArquivoDoCaso(string? Nome, string? Conteudo);

    [GeneratedRegex(@"<OutputType>\s*Exe\s*</OutputType>", RegexOptions.IgnoreCase)]
    private static partial Regex ProgramaDeConsole();

    private static async Task<ResultadoDaAcao> RodarCasosAsync(PastaDeProjeto pasta, AcaoNoProjeto acao, CancellationToken cancelado)
    {
        if (!pasta.Abrir)
            return new(false, "a opção Abrir está desligada");
        if (Tipo(pasta.Caminho) != "console")
            return new(false, "só serve para programas de console em .NET");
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
            TesteDeUso.MontarInteiro(copia, ProjetoUnico(pasta.Caminho)!, Arquivos(new DirectoryInfo(pasta.Caminho)).Where(a => a.Extension == ".cs").Select(a => a.FullName));
            var (compilou, demorou, texto) = await RodarAsync(copia, "dotnet build --nologo -v q -o pronto", PrazoDoComando, cancelado);
            if (compilou != 0 || demorou)
                return new(false, "O programa não compila:\n" + SaidaDoComando.Resumir(texto, onde => LinhaDoErro(copia, onde)));
            bool certo = true;
            var tudo = new StringBuilder();
            for (int i = 0; i < casos.Length; i++)
            {
                string lugar = Path.Combine(copia, $"caso{i + 1}");
                Copiar(new DirectoryInfo(Path.Combine(copia, "pronto")), lugar);
                foreach (var arquivo in casos[i].Arquivos ?? [])
                    await File.WriteAllTextAsync(Path.Combine(lugar, arquivo.Nome!), arquivo.Conteudo ?? "", cancelado);
                var (ok, relato) = await RodarCasoAsync(casos[i], lugar, cancelado);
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

    private static async Task<(bool Ok, string Relato)> RodarCasoAsync(Caso caso, string lugar, CancellationToken cancelado)
    {
        var inicio = new ProcessStartInfo("dotnet", [Path.Combine(lugar, "Teste.dll"), .. caso.Argumentos ?? []])
        {
            WorkingDirectory = lugar, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            // Um byte por letra, para decidir o alfabeto só depois de ler
            StandardOutputEncoding = Encoding.Latin1, StandardErrorEncoding = Encoding.Latin1, StandardInputEncoding = DoConsole,
        };
        using var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        bool demorou = false;
        Task<string> saida = LerAsync(processo.StandardOutput), erro = LerAsync(processo.StandardError);
        try
        {
            try
            {
                await processo.StandardInput.WriteAsync(caso.Entrada ?? "");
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
        else if (quebrou.Contains("Unhandled exception"))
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
