using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DevJR;

/// <summary>Roda uma cópia de um programa de console, em qualquer linguagem reconhecida, com os argumentos, o que seria digitado e os arquivos de cada caso, e compara o que saiu.</summary>
public sealed partial class Projeto
{
    private const int MaximoDeCasos = 12, LetrasLidas = 200_000, MaiorParaCopiar = 20 << 20, MaximoDeNomes = 20;
    private const string Inconclusivo = "INCONCLUSIVO";
    private const int EncerradoNoLinux = 124;      // o que o timeout devolve
    private static readonly TimeSpan TempoDoCaso = TimeSpan.FromSeconds(15);

    /// <summary>"Esperado", "Codigo" e "Apagados" vazios não são comparados; um programa que quebra sempre é defeito.</summary>
    private sealed record Caso(string[]? Argumentos, string? Entrada, ArquivoDoCaso[]? Arquivos, string? Esperado, int? Codigo, string[]? Apagados);
    private sealed record ArquivoDoCaso(string? Nome, string? Conteudo, int? Dias);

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
        DevJR.ProgramaDeConsole.Jeito? jeito = null;
        if (Tipo(pasta.Caminho) == "console" && (doNet = ConsoleDoNet(pasta.Caminho)) is null)
            jeito = DevJR.ProgramaDeConsole.Achar(pasta.Caminho, Arquivos(new DirectoryInfo(pasta.Caminho)));
        if (doNet is null && jeito is null)
            return new(false, Tipo(pasta.Caminho) == "api" ? "este projeto é um servidor, e não um programa de console: use chamar_api" : Linguagens.Achar(pasta.Caminho) is "PowerShell" or "bash" or "bat" ? "scripts não são executados aqui, porque falta o que os isola do computador da pessoa (os de bash pedem o bubblewrap, no Linux ou no WSL): confira o texto com conferir, releia a lógica e termine" : DevJR.ProgramaDeConsole.PorQueNao(pasta.Caminho, Arquivos(new DirectoryInfo(pasta.Caminho))));
        if (jeito is not { Isolado: true } && !ProgramaProtegido.Pronto)
            return new(false, ProgramaProtegido.Falta);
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
        if (casos.SelectMany(c => c.Arquivos ?? []).FirstOrDefault(a => !NomeDentro(a.Nome)) is { } ruim)
            return new(false, $"\"{ruim.Nome}\" não serve: use o nome do arquivo, ou pasta/nome, sempre dentro da pasta de teste");

        string copia = Path.Combine(Testes, acao.Pedido + "-console");
        try
        {
            ApagarTeste(copia);
            string pronto = Path.Combine(copia, "pronto"), montar = "dotnet build --nologo -v q -o pronto", ondeMontar = copia;
            bool certo = true, barrado = false;
            var tudo = new StringBuilder();
            if (doNet is not null)
                TesteDeUso.MontarInteiro(copia, doNet, doNet.EndsWith(".fsproj") ? TesteDeUso.NaOrdem(doNet) : Arquivos(new DirectoryInfo(pasta.Caminho)).Where(a => a.Extension == (doNet.EndsWith(".vbproj") ? ".vb" : ".cs")).Select(a => a.FullName));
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
                {
                    string destino = Path.Combine(lugar, arquivo.Nome!);
                    Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
                    await File.WriteAllTextAsync(destino, arquivo.Conteudo ?? "", cancelado);
                    if (arquivo.Dias is { } dias)
                        File.SetLastWriteTime(destino, DateTime.Now.AddDays(-Math.Clamp(dias, 0, 20_000)));
                }
                var (ok, relato) = await RodarCasoAsync(casos[i], lugar, pasta.Caminho, jeito, cancelado);
                certo &= ok;
                barrado |= relato.StartsWith(Inconclusivo);
                tudo.Append(casos.Length == 1 ? "" : $"Caso {i + 1}, argumentos [{string.Join(", ", casos[i].Argumentos ?? [])}]:\n").AppendLine(relato);
            }
            string saida = (barrado && casos.Length > 1 ? Inconclusivo + " em parte\n" : "") + tudo.ToString().TrimEnd();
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

    private static async Task<(bool Ok, string Relato)> RodarCasoAsync(Caso caso, string lugar, string raiz, DevJR.ProgramaDeConsole.Jeito? jeito, CancellationToken cancelado)
    {
        var inicio = ComoAbrir(caso, lugar, jeito);
        bool isolado = jeito is { Isolado: true };
        inicio.Environment["PYTHONIOENCODING"] = "utf-8";
        if (jeito?.Programa == "node" && Path.Combine(raiz, "node_modules") is var pacotes && Directory.Exists(pacotes))
            inicio.Environment["NODE_PATH"] = pacotes;      // antes da proteção, que olha de onde ele lê
        using var isolamento = !isolado ? ProgramaProtegido.Levar(inicio) : OperatingSystem.IsWindows() && !ScriptIsolado.PeloWsl(inicio) ? AreaIsolada.Levar(inicio) : null;
        (inicio.CreateNoWindow, inicio.RedirectStandardInput, inicio.RedirectStandardOutput, inicio.RedirectStandardError) = (true, true, true, true);
        // Um byte por letra, para decidir o alfabeto só depois de ler
        inicio.StandardOutputEncoding = inicio.StandardErrorEncoding = Encoding.Latin1;
        inicio.StandardInputEncoding = jeito is null ? DoConsole : new UTF8Encoding(false);
        var antes = ArquivosEm(lugar);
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
        // O programa não sabe que está numa cópia: os caminhos completos voltam a ser os do projeto
        string comPasta = Linhas(Decifrar(await erro)), escrito = SemPasta(Linhas(Decifrar(await saida))), quebrou = SemPasta(comPasta);
        if (comPasta.Contains(ScriptIsolado.PastaNoPowerShell) || comPasta.Contains("NotSupportedException"))
            quebrou += "\n(No teste, a pasta atual se chama Teste:\\. Para o .NET e para outros programas, use o FullName do arquivo ou (Get-Location).ProviderPath)";
        var depois = ArquivosEm(lugar);
        string[] apagados = [.. antes.Keys.Except(depois.Keys)], criados = [.. depois.Keys.Except(antes.Keys)], mudados = [.. depois.Where(a => antes.TryGetValue(a.Key, out var era) && era != a.Value).Select(a => a.Key)];
        string relato = $"{(ComONomeDoPrograma(caso, jeito) ? $"(Tirei {caso.Argumentos![0]} dos argumentos: é o próprio programa, que já é aberto)\n" : "")}código {(demorou ? "nenhum" : processo.ExitCode)}, escreveu:\n{(escrito == "" ? "(nada)" : escrito)}{(quebrou == "" ? "" : "\nna saída de erro:\n" + quebrou)}{Lista("apagou", apagados)}{Lista("criou", criados)}{Lista("mudou", mudados)}";
        bool quebrouMesmo = (isolado ? ScriptIsolado.Quebrou() : Quebrou()).IsMatch(quebrou);
        if (OperatingSystem.IsWindows() && processo.ExitCode is AreaIsolada.NaoAbriu or AreaIsolada.NemComecou)
            return (false, $"{Inconclusivo}: o programa não chegou a começar. {quebrou}");
        demorou |= isolado && processo.ExitCode == EncerradoNoLinux;
        // Recusar um valor que o próprio parâmetro não aceita é o certo quando o caso espera um erro
        if (caso.Codigo is > 0 && caso.Codigo == processo.ExitCode && quebrou.Contains("ParameterArgument"))
            quebrouMesmo = false;
        List<string> defeitos = [];
        if (demorou)
            defeitos.Add($"não terminou em {TempoDoCaso.TotalSeconds:0} segundos: ele espera mais alguma coisa digitada ou ficou girando");
        else if (quebrouMesmo)
            defeitos.Add("o programa quebrou");
        else if (caso.Codigo is { } codigo && codigo != processo.ExitCode)
            defeitos.Add($"o código devia ser {codigo}, e foi {processo.ExitCode}");
        else if (isolado && caso.Codigo is null && processo.ExitCode != 0)
            defeitos.Add($"terminou com o código {processo.ExitCode}; se é o certo neste caso, mande-o em codigo");
        if (!demorou && caso.Esperado is { } esperado && Diferenca(SemPasta(Linhas(esperado)), escrito) is { } diferenca)
            defeitos.Add(diferenca);
        if (caso.Apagados is { } devem && devem.Select(Barras).ToHashSet(StringComparer.OrdinalIgnoreCase) is var certos && !certos.SetEquals(apagados))
            defeitos.Add($"devia apagar [{string.Join(", ", certos.Order())}], e apagou [{string.Join(", ", apagados)}]");
        if (defeitos.Count == 0)
            return (true, relato);
        // As mensagens do cmd não dizem o que está errado ("f foi inesperado neste momento"); a leitura do arquivo diz
        string script = isolado ? Path.Combine(raiz, QualScript(caso, jeito!) ?? jeito!.Programa) : "";
        if (isolado && ScriptsDoProjeto.ArmadilhasDoBat(script) is { Count: > 0 } armadilhas)
            return (false, $"ERRADO: {string.Join("; ", defeitos)}\nNo arquivo, conserte primeiro: {string.Join("; ", armadilhas)}\n{relato}");
        if (!isolado && ProgramaProtegido.Barrado().IsMatch(quebrou + escrito))
            return (false, $"{Inconclusivo}: {string.Join("; ", defeitos)}\n{ProgramaProtegido.Explicar(relato)}");
        return (false, isolado && !quebrouMesmo && ScriptIsolado.Barrado().IsMatch(quebrou + escrito)
            ? $"{Inconclusivo}: o script roda isolado, só com a pasta de teste: sem rede, sem serviços, sem registro e sem as outras pastas do computador. Ele pediu algo disso, ou recebeu um caminho de fora. Se dá para provar com arquivos da pasta de teste, mande outro caso; se não dá, diga à pessoa que essa parte não foi provada{(ScriptsDoProjeto.BatComPowerShell(script) ? ". O PowerShell chamado por um .bat não abre a pasta de teste: com os comandos do próprio cmd, dá para provar" : "")}\n{string.Join("; ", defeitos)}\n{relato}"
            : $"ERRADO: {string.Join("; ", defeitos)}\n{relato}");

        string SemPasta(string texto) => texto.Replace(lugar + Path.DirectorySeparatorChar, "", StringComparison.OrdinalIgnoreCase).Replace(lugar, ".", StringComparison.OrdinalIgnoreCase).Replace(ScriptIsolado.PastaNoPowerShell, "").Replace(ScriptIsolado.PastaNoLinux, "");

        static string Lista(string oque, string[] nomes) => nomes.Length == 0 ? "" : $"\n{oque}: {string.Join(", ", nomes.Order().Take(MaximoDeNomes))}{(nomes.Length > MaximoDeNomes ? $" e mais {nomes.Length - MaximoDeNomes}" : "")}";
    }

    // Com vários scripts, o primeiro argumento diz qual; só os do projeto, e não um arquivo do caso
    private static string? QualScript(Caso caso, DevJR.ProgramaDeConsole.Jeito jeito) =>
        caso.Argumentos is [var primeiro, ..] ? jeito.Scripts.Find(s => Barras(s).Equals(Barras(primeiro), StringComparison.OrdinalIgnoreCase)) : null;

    private static ProcessStartInfo ComoAbrir(Caso caso, string lugar, DevJR.ProgramaDeConsole.Jeito? jeito)
    {
        string[] argumentos = caso.Argumentos ?? [];
        if (jeito is { Isolado: true })
        {
            string? dito = QualScript(caso, jeito);
            return ScriptIsolado.Preparar(lugar, dito ?? jeito.Programa, dito is null ? argumentos : argumentos[1..]);
        }
        if (ComONomeDoPrograma(caso, jeito))
            argumentos = argumentos[1..];
        string programa = jeito?.Programa ?? "dotnet", montado = Path.Combine(lugar, programa);
        return new(File.Exists(montado) ? montado : programa, [.. jeito?.Antes ?? [Path.Combine(lugar, "Teste.dll")], .. argumentos]) { WorkingDirectory = lugar };
    }

    // "relatorio.py vendas.csv": o modelo repete o nome do script, como faria no terminal, e o programa receberia um argumento a mais
    private static bool ComONomeDoPrograma(Caso caso, DevJR.ProgramaDeConsole.Jeito? jeito) =>
        jeito is { Isolado: false, Montar: "", Antes: [.., var script] } && caso.Argumentos is [var primeiro, ..] && Barras(primeiro) == Barras(script);

    // Um atalho de pasta criado pelo programa levaria a olhar, daqui de fora, os arquivos da pessoa
    private static readonly EnumerationOptions SemAtalhos = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true };

    private static Dictionary<string, (long, DateTime)> ArquivosEm(string pasta) =>
        new DirectoryInfo(pasta).EnumerateFiles("*", SemAtalhos).Where(a => !a.FullName.Contains("__pycache__")).ToDictionary(a => Barras(Path.GetRelativePath(pasta, a.FullName)), a => (a.Length, a.LastWriteTimeUtc));

    private static string Barras(string nome) => nome.Replace('\\', '/');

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

    private static bool NomeDentro(string? nome) => nome is { Length: > 0 } && Barras(nome).Split('/').All(p => p.Trim(' ', '.') != "" && p.IndexOfAny(Path.GetInvalidFileNameChars()) < 0);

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
