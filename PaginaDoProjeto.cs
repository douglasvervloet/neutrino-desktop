using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;

namespace DevJR;

/// <summary>
/// A página da web de um projeto: descobre como ela se abre, liga uma cópia sem os dados da pessoa, mede o que aparece
/// numa tela grande e numa de celular, e segue um roteiro como uma pessoa faria.
/// </summary>
public static partial class PaginaDoProjeto
{
    private const int MaximoDePaginas = 4, LetrasDaSaida = 6000;
    private static readonly (int Largura, int Altura)[] Tamanhos = [(1280, 800), (390, 800)];
    private static readonly string[] PastasDaPagina = ["", "public", "www", "site", "static", "docs", "src"], Dados = [".db", ".db3", ".sqlite", ".sqlite3", ".db-wal", ".db-shm"];
    internal static bool DeDados(string final) => Dados.Contains(final.ToLowerInvariant());
    private static readonly TimeSpan PrazoParaLigar = TimeSpan.FromSeconds(25);

    /// <summary>O programa que serve a página, ou a pasta quando basta servir os arquivos.</summary>
    public sealed record Jeito(string Programa, string[] Dados, string PastaDosArquivos = "", string Primeira = "", bool Montar = false);

    [GeneratedRegex(@"Sdk=""Microsoft\.NET\.Sdk\.Web""", RegexOptions.IgnoreCase)]
    private static partial Regex ComServidorNet();

    [GeneratedRegex(@"\b(Flask|FastAPI|Bottle|HTTPServer|TCPServer|make_server|uvicorn|aiohttp|CherryPy|tornado)\b")]
    private static partial Regex ServidorEmPython();

    [GeneratedRegex(@"\bcreateServer\s*\(|\bexpress\s*\(|\bfastify\s*\(|\bnew Koa\b|\bserve\s*\(")]
    private static partial Regex ServidorEmNode();

    // Estes precisam ser montados antes de abrir, e o index.html deles sozinho fica em branco
    [GeneratedRegex(@"""(vite|react-scripts|next|nuxt|@angular/core|webpack|parcel|astro|svelte)""\s*:")]
    internal static partial Regex PrecisaMontar();

    [GeneratedRegex(@"https?://(localhost|127\.0\.0\.1|0\.0\.0\.0|\[::\]|\[::1\]):(?<porta>\d+)")]
    private static partial Regex Endereco();

    [GeneratedRegex(@"(?:\bport\b\s*[=:]\s*|\blisten\s*\(\s*|\|\|\s*|['""]\s*,\s*)(?<porta>\d{4,5})\b", RegexOptions.IgnoreCase)]
    private static partial Regex PortaNoCodigo();

    /// <summary>Como abrir a página deste projeto; nulo quando ele não é da web ou precisa ser montado antes.</summary>
    public static Jeito? Achar(string raiz)
    {
        if (Directory.GetFiles(raiz, "*.??proj").Where(p => Path.GetExtension(p) is ".csproj" or ".vbproj").ToArray() is { Length: > 0 } projetos)
        {
            if (projetos.Length > 1 || !ComServidorNet().IsMatch(File.ReadAllText(projetos[0])))
                return null;
            string bin = Path.Combine(raiz, "bin");
            var pronto = !Directory.Exists(bin) ? null : new DirectoryInfo(bin).EnumerateFiles("*.runtimeconfig.json", SearchOption.AllDirectories).MaxBy(a => a.LastWriteTimeUtc);
            return new("dotnet", pronto is null ? [] : [Path.GetRelativePath(raiz, pronto.FullName).Replace(".runtimeconfig.json", ".dll"), "--urls", "http://127.0.0.1:{porta}"]);
        }
        if (Servidor(raiz, "*.py", ["app.py", "main.py", "server.py", "servidor.py"], ServidorEmPython()) is { } python)
            return new(Python(raiz), ["-u", python]);
        string pacote = Path.Combine(raiz, "package.json");
        if (File.Exists(pacote) && PrecisaMontar().IsMatch(File.ReadAllText(pacote)))
            return PaginaMontada.Serve(pacote) ? new("", [], Montar: true) : null;
        if (Servidor(raiz, "*.js", ["server.js", "servidor.js", "app.js", "index.js"], ServidorEmNode()) is { } node)
            return new("node", [node]);
        foreach (string pasta in PastasDaPagina.Select(p => Path.Combine(raiz, p)).Where(Directory.Exists))
        {
            string inicial = Path.Combine(pasta, "index.html");
            if ((File.Exists(inicial) ? inicial : Directory.EnumerateFiles(pasta, "*.html").Order().FirstOrDefault()) is { } pagina)
                return new("", [], pasta, Path.GetFileName(pagina));
        }
        return null;
    }

    // O arquivo que abre um servidor: primeiro os nomes de costume
    private static string? Servidor(string raiz, string padrao, string[] nomes, Regex marca) =>
        Directory.EnumerateFiles(raiz, padrao).Where(a => new FileInfo(a).Length < 1 << 20 && !Path.GetFileName(a).StartsWith("test") && marca.IsMatch(File.ReadAllText(a)))
            .Select(a => Path.GetFileName(a)).OrderBy(a => Array.IndexOf(nomes, a) is var i && i < 0 ? nomes.Length : i).ThenBy(a => a).FirstOrDefault();

    internal static string Python(string raiz)
    {
        string dentro = OperatingSystem.IsWindows() ? @"Scripts\python.exe" : "bin/python";
        return new[] { ".venv", "venv" }.Select(v => Path.Combine(raiz, v, dentro)).FirstOrDefault(File.Exists) ?? (OperatingSystem.IsWindows() ? "python" : "python3");
    }

    /// <summary>Abre a página e as que ela liga, mede nos dois tamanhos e fotografa.</summary>
    public static Task<ResultadoDaAcao> OlharAsync(string raiz, IEnumerable<FileInfo> arquivos, string copia, bool comFotos, CancellationToken cancelado) => ComPaginaAsync(raiz, arquivos, copia, async (navegador, inicio) =>
    {
        var problemas = new List<string>();
        var fotos = new List<string>();
        var controles = new List<IReadOnlyList<ControleNaFoto>>();
        var paraVer = new List<string> { inicio };
        for (int i = 0; i < paraVer.Count; i++)
        {
            string onde = paraVer.Count > 1 ? $"Na página {new Uri(paraVer[i]).AbsolutePath}: " : "";
            foreach (var (largura, altura) in Tamanhos)
            {
                await navegador.TamanhoAsync(largura, altura);
                if (largura == Tamanhos[0].Largura)
                    await navegador.IrAsync(paraVer[i], cancelado);
                else
                    await navegador.AssentarAsync(cancelado);
                problemas.AddRange(Textos(await navegador.ChamarAsync("medir")).Select(p => onde + p));
                // A de celular só da primeira: cada foto ocupa a conversa
                if (comFotos && (largura == Tamanhos[0].Largura || i == 0))
                {
                    fotos.Add(await navegador.FotografarAsync());
                    var vistos = (await navegador.ChamarAsync("controles") as JsonArray ?? []).Select(c => new ControleNaFoto((string)c!["nome"]!, (int)c["x"]!, (int)c["y"]!, (int)c["largura"]!, (int)c["altura"]!));
                    controles.Add([new($"página {new Uri(paraVer[i]).AbsolutePath}", 0, 0, largura, altura), .. vistos]);
                }
            }
            problemas.AddRange(navegador.TirarErros().Select(e => onde + e));
            foreach (string outra in Textos(await navegador.ChamarAsync("paginas")))
                if (paraVer.Count < MaximoDePaginas && !paraVer.Contains(outra))
                    paraVer.Add(outra);
        }
        problemas = [.. problemas.Distinct()];
        return new(problemas.Count == 0, string.Join('\n', problemas), Fotos: fotos, Controles: controles);
    }, cancelado);

    /// <summary>Segue o roteiro, um passo por linha, e diz o que aconteceu em cada um.</summary>
    public static Task<ResultadoDaAcao> UsarAsync(string raiz, IEnumerable<FileInfo> arquivos, string copia, string roteiro, CancellationToken cancelado)
    {
        var (respostas, passos) = PaginaMontada.Separar(roteiro);
        return SeguirAsync(raiz, arquivos, copia, passos, respostas, cancelado);
    }

    private static Task<ResultadoDaAcao> SeguirAsync(string raiz, IEnumerable<FileInfo> arquivos, string copia, string roteiro, string[] respostas, CancellationToken cancelado) => ComPaginaAsync(raiz, arquivos, copia, async (navegador, inicio) =>
    {
        var passos = roteiro.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var texto = new StringBuilder();
        var avisos = new List<string>();      // os do último passo que mexeu na página
        await navegador.TamanhoAsync(Tamanhos[0].Largura, Tamanhos[0].Altura);
        await navegador.IrAsync(inicio, cancelado);
        bool passou = true;
        for (int i = 0; i < passos.Length && passou; i++)
        {
            var (verbo, alvo, valor) = Separar(passos[i]);
            string proximo = i + 1 < passos.Length ? passos[i + 1] : "";
            bool responde = proximo.StartsWith("responder ", StringComparison.OrdinalIgnoreCase);
            if (verbo != "responder")
                navegador.Resposta = responde ? proximo[10..] : "";
            string feito;
            try
            {
                feito = await FazerAsync(navegador, inicio, verbo, alvo, valor, avisos, cancelado);
            }
            catch (IOException e)
            {
                feito = e.Message;
            }
            // Recusar um valor errado com 4xx é o certo; o passo "ver" é que diz se a página explicou
            var erros = navegador.TirarErros();
            var recusas = erros.Where(e => Recusa().IsMatch(e)).ToList();
            erros.RemoveAll(recusas.Contains);
            if (feito == "" && erros.Count > 0)
                feito = "a página deu erro: " + string.Join('\n', erros);
            if (feito == "" && responde && avisos.Count == 0)
                feito = "não apareceu nenhum aviso para responder. Se a pergunta está na própria página, use clicar";
            if (feito == "não aparece" && !passos.Take(i).Any(p => p.Contains(alvo, StringComparison.OrdinalIgnoreCase)))
                feito += ". Cada roteiro começa com os dados vazios: se isto foi cadastrado em outro roteiro, cadastre de novo neste, antes de procurar";
            passou = feito == "";
            string apareceu = verbo is "ver" or "não ver" or "responder" || avisos.Count == 0 ? "" : $" (apareceu o aviso \"{string.Join("\", \"", avisos)}\")";
            apareceu += recusas.Count == 0 ? "" : $" ({string.Join("; ", recusas)})";
            texto.Append(passou ? $"{i + 1}. {passos[i]}: ok{apareceu}" : $"FALHOU no passo {i + 1}, \"{passos[i]}\": {feito}{apareceu}").Append('\n');
        }
        texto.Append(passou ? "\nNo fim:\n" : "\nNa página agora:\n").Append((string?)await navegador.ChamarAsync("resumo"));
        return new(passou, texto.Length > LetrasDaSaida ? texto.ToString(0, LetrasDaSaida) : texto.ToString());
    }, cancelado, respostas);

    [GeneratedRegex(@" respondeu 4\d\d$")]
    private static partial Regex Recusa();

    [GeneratedRegex(@"^\W*(?<verbo>clicar|escrever|escolher|responder|recarregar|fechar|ir|não ver|nao ver|ver)\b\s*(?<alvo>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex Passo();

    private static (string Verbo, string Alvo, string Valor) Separar(string passo)
    {
        var m = Passo().Match(passo);
        string verbo = m.Groups["verbo"].Value.ToLowerInvariant().Replace("nao", "não"), alvo = m.Groups["alvo"].Value.Trim(), valor = "";
        if (verbo is "escrever" or "escolher" && alvo.IndexOf('=') is > 0 and var igual)
            (alvo, valor) = (alvo[..igual], alvo[(igual + 1)..]);
        return (verbo, alvo.Trim().Trim('"', '“', '”'), valor.Trim().Trim('"', '“', '”'));
    }

    // Vazio: deu certo
    private static async Task<string> FazerAsync(Navegador navegador, string inicio, string verbo, string alvo, string valor, List<string> avisos, CancellationToken cancelado)
    {
        switch (verbo)
        {
            case "responder":      // já foi respondido quando o aviso apareceu
                return "";
            case "ver" or "não ver":
                // A página pode demorar a mostrar; e o que não deve aparecer pode demorar a sumir
                bool esta = false;
                for (int vez = 0; vez < 8; vez++)
                {
                    esta = (bool)(await navegador.ChamarAsync("tem", alvo))! || verbo == "ver" && avisos.Any(a => a.Contains(alvo, StringComparison.OrdinalIgnoreCase));
                    if (esta == (verbo == "ver"))
                        return "";
                    await Task.Delay(250, cancelado);
                }
                return esta ? "ainda aparece" : "não aparece";
        }
        avisos.Clear();
        JsonNode? r = null;
        switch (verbo)
        {
            case "recarregar":
                await navegador.RecarregarAsync(cancelado);
                break;
            case "ir":
                await navegador.IrAsync(new Uri(new Uri(inicio), new Uri(alvo, UriKind.RelativeOrAbsolute) is { IsAbsoluteUri: true } todo ? todo.PathAndQuery : alvo).ToString(), cancelado);
                break;
            case "fechar":
                r = await navegador.ChamarAsync("clicar", "Fechar");
                break;
            case "clicar":
                r = await navegador.ChamarAsync("clicar", alvo);
                break;
            case "escrever" or "escolher":
                r = await navegador.ChamarAsync(verbo, alvo, valor);
                break;
            default:
                return "não conheço este passo. Use clicar, escrever, escolher, responder, recarregar, ir, ver ou não ver";
        }
        if ((string?)r?["erro"] is { } erro)
            return erro;
        if ((string?)r?["digitar"] is { } digitar)
        {
            await navegador.DigitarAsync(digitar);
            if ((string?)(await navegador.ChamarAsync("escrito", digitar))?["erro"] is { } ficou)
                return ficou;
        }
        if (r?["x"] is { } x)
            await navegador.ClicarAsync((double)x, (double)r["y"]!);
        await navegador.AssentarAsync(cancelado);
        avisos.AddRange(navegador.TirarAvisos());
        return "";
    }

    private static IEnumerable<string> Textos(JsonNode? lista) => lista?.AsArray().Select(t => (string)t!) ?? [];

    // ---------- ligar a cópia ----------

    private static async Task<ResultadoDaAcao> ComPaginaAsync(string raiz, IEnumerable<FileInfo> arquivos, string copia, Func<Navegador, string, Task<ResultadoDaAcao>> fazer, CancellationToken cancelado, string[]? respostas = null)
    {
        if (Achar(raiz) is not { } jeito)
            return new(true, "");
        if (Navegador.Achar() is not { } programa)
            return new(true, "não achei o Edge nem o Chrome para abrir a página; siga sem isto");
        if (jeito.Montar)
            return await PaginaMontada.ComElaAsync(raiz, copia, respostas ?? [], (endereco, servidor) => ComNavegadorAsync(endereco, servidor), cancelado);
        if (jeito.Programa == "")
        {
            await using var servidor = ServirArquivos(jeito.PastaDosArquivos);
            await servidor.StartAsync(cancelado);
            return await ComNavegadorAsync($"{servidor.Urls.First()}/{Uri.EscapeDataString(jeito.Primeira)}");
        }
        if (jeito.Dados.Length == 0)
            return new(true, "");      // ainda não foi compilado
        return await LigarAsync(raiz, jeito, arquivos, copia, semInternet: false, (endereco, _) => ComNavegadorAsync(endereco), cancelado);

        async Task<ResultadoDaAcao> ComNavegadorAsync(string endereco, PaginaMontada.Servidor? montada = null)
        {
            await using var navegador = await Navegador.AbrirAsync(programa, Path.Combine(copia, "navegador"), cancelado);
            if (montada is not null)
                navegador.Ignorar = montada.FaltaDeServidor;
            return await fazer(navegador, endereco);
        }
    }

    /// <summary>Liga uma cópia do servidor do projeto, sem os dados da pessoa, e a fecha no fim. "usar" recebe o endereço e o que o servidor escreveu.</summary>
    internal static async Task<ResultadoDaAcao> LigarAsync(string raiz, Jeito jeito, IEnumerable<FileInfo> arquivos, string copia, bool semInternet, Func<string, Func<string>, Task<ResultadoDaAcao>> usar, CancellationToken cancelado)
    {
        if (!ProgramaProtegido.Pronto)
            return new(true, ProgramaProtegido.Falta);
        string site = Path.Combine(copia, "site");
        foreach (var arquivo in arquivos.Where(a => !Dados.Contains(a.Extension.ToLowerInvariant())))
            Copiar(arquivo.FullName);
        if (jeito.Programa == "dotnet")
            foreach (string arquivo in Directory.GetFiles(Path.GetDirectoryName(Path.Combine(raiz, jeito.Dados[0]))!, "*", SearchOption.AllDirectories).Where(a => !Dados.Contains(Path.GetExtension(a).ToLowerInvariant())))
                Copiar(arquivo);

        int porta = PortaLivre();
        // Há quem escreva a porta no código. Se outro programa já a usa, seria ele a responder, e não a página
        var doCodigo = jeito.Programa == "dotnet" ? [] : PortaNoCodigo().Matches(File.ReadAllText(Path.Combine(raiz, jeito.Dados[^1]))).Select(m => int.Parse(m.Groups["porta"].Value)).Where(p => p is > 1023 and < 65536).Distinct().ToArray();
        if (doCodigo.FirstOrDefault(Atende) is > 0 and var ocupada)
            return new(false, $"a porta {ocupada} já está em uso por outro programa. Use a da variável de ambiente PORT, e {ocupada} só quando ela não existir");

        var inicio = new ProcessStartInfo(jeito.Programa, jeito.Dados.Select(d => d.Replace("{porta}", porta.ToString())))
        {
            WorkingDirectory = site, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        inicio.Environment["PORT"] = porta.ToString();
        inicio.Environment["PYTHONIOENCODING"] = "utf-8";
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        inicio.Environment["NODE_PATH"] = Path.Combine(raiz, "node_modules");
        // O teste de uma API não pode chegar a outros sistemas
        if (semInternet)
        {
            foreach (string nome in (string[])["HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "http_proxy", "https_proxy"])
                inicio.Environment[nome] = "http://127.0.0.1:9";
            (inicio.Environment["NO_PROXY"], inicio.Environment["NODE_USE_ENV_PROXY"]) = ("localhost,127.0.0.1", "1");
        }
        using var casa = ProgramaProtegido.Levar(inicio);
        using var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        var saida = new System.Collections.Concurrent.ConcurrentQueue<string>();
        processo.OutputDataReceived += (_, l) => { if (!string.IsNullOrWhiteSpace(l.Data)) saida.Enqueue(l.Data.TrimEnd()); };
        processo.ErrorDataReceived += (_, l) => { if (!string.IsNullOrWhiteSpace(l.Data)) saida.Enqueue(l.Data.TrimEnd()); };
        processo.BeginOutputReadLine();
        processo.BeginErrorReadLine();
        try
        {
            int? atende = null;
            for (var tempo = Stopwatch.StartNew(); atende is null; await Task.Delay(150, cancelado))
            {
                if (processo.HasExited)
                {
                    await Task.Delay(300, cancelado);      // as últimas linhas chegam logo depois do fim
                    return new(false, $"O servidor da página fechou sozinho.\n{Escrito()}");
                }
                if (tempo.Elapsed > PrazoParaLigar)
                    return new(false, $"O servidor ligou, mas não atendeu em {PrazoParaLigar.TotalSeconds} segundos. Use a porta da variável de ambiente PORT, quando ela existir.\n{Escrito()}");
                var portas = saida.Select(l => Endereco().Match(l)).Where(m => m.Success).Select(m => int.Parse(m.Groups["porta"].Value)).Append(porta).Concat(doCodigo);
                atende = portas.Where(p => p is > 0 and < 65536).Distinct().Where(Atende).Select(p => (int?)p).FirstOrDefault();
            }
            var r = await usar($"http://127.0.0.1:{atende}/", Escrito);
            // O motivo de um erro 500 está no que o servidor escreveu
            return r.Ok || !r.Texto.Contains("respondeu 5") ? r : r with { Texto = $"{r.Texto}\n\nO servidor escreveu:\n{Escrito()}" };
        }
        finally
        {
            await Processos.EncerrarAsync(processo);
        }

        string Escrito()
        {
            string tudo = string.Join('\n', saida).Replace(site + Path.DirectorySeparatorChar, "", StringComparison.OrdinalIgnoreCase);
            return tudo == "" ? "Não escreveu nenhum erro." : ProgramaProtegido.Explicar(tudo.Length > 2500 ? tudo[^2500..] : tudo);
        }

        void Copiar(string arquivo)
        {
            string para = Path.Combine(site, Path.GetRelativePath(raiz, arquivo));
            Directory.CreateDirectory(Path.GetDirectoryName(para)!);
            File.Copy(arquivo, para, overwrite: true);
        }
    }

    // Uma página só de arquivos também precisa de servidor: aberta direto do disco, módulos e fetch não funcionam
    private static WebApplication ServirArquivos(string pasta)
    {
        var construtor = WebApplication.CreateSlimBuilder();
        construtor.Logging.ClearProviders();
        construtor.WebHost.UseUrls("http://127.0.0.1:0");
        var app = construtor.Build();
        app.UseFileServer(new FileServerOptions { FileProvider = new PhysicalFileProvider(pasta) });
        return app;
    }

    private static int PortaLivre()
    {
        using var escuta = new TcpListener(IPAddress.Loopback, 0);
        escuta.Start();
        return ((IPEndPoint)escuta.LocalEndpoint).Port;
    }

    private static bool Atende(int porta)
    {
        try
        {
            using var cliente = new TcpClient();
            return cliente.ConnectAsync(IPAddress.Loopback, porta).Wait(200) && cliente.Connected;
        }
        catch (AggregateException)
        {
            return false;
        }
    }
}
