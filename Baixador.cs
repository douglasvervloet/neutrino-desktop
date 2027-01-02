using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DevJR;

/// <summary>Baixa o motor e o modelo, um por vez e só quando a pessoa pede. Nada é usado antes de o SHA-256 conferir.</summary>
public sealed class Baixador
{
    private static readonly TimeSpan SemResposta = TimeSpan.FromSeconds(30);
    private const long Folga = 1L << 30;   // espaço que sobra no disco depois de baixar
    private readonly Configuracao _config;
    private readonly Motor _motor;
    private readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly Lock _trava = new();
    private CancellationTokenSource? _cancelar;
    private string _nome = "", _id = "";
    private long _baixado, _total;
    private bool _conferindo, _semInternet;

    public Baixador(Configuracao config, Motor motor)
    {
        _config = config;
        _motor = motor;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("devjr");
    }

    // Um pedaço de um arquivo maior: "Cabeca" é o que se escreve antes dele e "Inicio", onde ele começa no site
    private sealed record Arquivo(string Link, string Sha256, long Tamanho, byte[]? Cabeca = null, long Inicio = 0);

    // O leitor de fotos é um pedaço do Inkling-2-Mini (Apache-2.0), de uma versão fixa; o SHA-256 é o do arquivo montado aqui
    private const string LinkDasFotos = "https://huggingface.co/thinkingmachines/Inkling-2-Mini/resolve/5703cc202c340ac1bfcaa761345d5fd4cfc1d21c/model-00001-of-00001.safetensors";
    private const string Sha256DasFotos = "2d43e37dcc86ed0a3bcde1ec79d6d8bfd54ca3aab54defb50aafc1b80eee41c7";

    /// <summary>"Modelo: 43%" durante um download; vazio quando não há nenhum.</summary>
    public string Andamento => _cancelar is null ? "" : _total == 0 ? $"{_nome}: começando" : $"{_nome}: {100 * _baixado / _total}%";

    /// <summary>Tudo o que se baixa por aqui, tenha vindo ou não, e como está indo. Os tamanhos são aproximados, só para mostrar.</summary>
    public object Situacao(Atualizacoes atualizacoes)
    {
        var motor = _config.Motor;
        List<object> itens = [];
        if (motor.Projeto != "")
            itens.Add(new { id = "motor", nome = "Motor", bytes = 12L << 20, pronto = !_config.FaltaOMotor, atualiza = !_config.FaltaOMotor && atualizacoes.TemVersaoNova(motor.Projeto) });
        itens.Add(new { id = "modelo", nome = "Modelo", bytes = 4_868_000_000, pronto = _config.ModeloFaltando.Count == 0 });
        if (_config.EscolheMemoria)
            itens.Add(new { id = "auxiliar", nome = "Modelo auxiliar", bytes = 138_000_000L, pronto = File.Exists(_config.ModeloAuxiliar) });
        if (motor.Projeto == Configuracao.ProjetoDoMotor)
            itens.Add(new { id = "fotos", nome = "Leitor de fotos", bytes = 607L << 20, pronto = _config.LeFotos, opcional = true });
        return new { itens, pasta = Path.GetFullPath(_config.PastaDoModelo), livre = Livre(_config.PastaDoModelo), agora = _cancelar is null ? "" : _id, baixado = _baixado, total = _total, conferindo = _conferindo, sem_internet = _semInternet, erro = Erro };
    }

    private static long Livre(string pasta)
    {
        try
        {
            return new DriveInfo(Path.GetFullPath(pasta)).AvailableFreeSpace;
        }
        catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return -1;      // pasta da rede ou disco tirado: o download dirá
        }
    }

    /// <summary>Por que o último download parou; vazio se deu certo.</summary>
    public string Erro { get; private set; } = "";

    /// <summary>Começa a baixar e volta na hora. Devolve o motivo quando não dá.</summary>
    public string Comecar(string id)
    {
        lock (_trava)
        {
            if (_cancelar is not null)
                return "Já há um download em andamento";
            Func<CancellationToken, Task>? trabalho = id switch
            {
                "motor" when _config.Motor.Projeto != "" => BaixarMotorAsync,
                "modelo" => BaixarModeloAsync,
                "fotos" => BaixarFotosAsync,
                "auxiliar" => BaixarAuxiliarAsync,
                "aplicativo" when TrocaOAplicativo => BaixarAplicativoAsync,
                "tudo" => c => BaixarTudoAsync(comFotos: false, c),
                "tudo-com-fotos" => c => BaixarTudoAsync(comFotos: true, c),
                _ => null,
            };
            if (trabalho is null)
                return "Este motor não tem download";
            _cancelar = new CancellationTokenSource();
            Erro = "";
            Agora(id);
            _ = Task.Run(() => FazerAsync(trabalho, _cancelar.Token));
            return "";
        }
    }

    private void Agora(string id) => (_id, _nome, _baixado, _total) = (id, id switch { "motor" => "Motor", "fotos" => "Leitor de fotos", "auxiliar" => "Modelo auxiliar", "aplicativo" => "Aplicativo", _ => "Modelo" }, 0, 0);

    // O que falta, na ordem, do menor para o que demora: o primeiro já mostra que funciona
    private async Task BaixarTudoAsync(bool comFotos, CancellationToken cancelado)
    {
        if (_config.FaltaOMotor)
            await UmAsync("motor", BaixarMotorAsync);
        if (_config.EscolheMemoria && !File.Exists(_config.ModeloAuxiliar))
            await UmAsync("auxiliar", BaixarAuxiliarAsync);
        if (_config.ModeloFaltando.Count > 0)
            await UmAsync("modelo", BaixarModeloAsync);
        if (comFotos && !_config.LeFotos)
            await UmAsync("fotos", BaixarFotosAsync);

        Task UmAsync(string id, Func<CancellationToken, Task> baixar)
        {
            Agora(id);
            return baixar(cancelado);
        }
    }

    /// <summary>Para o download; o que já veio fica guardado e continua dali na próxima vez.</summary>
    public void Cancelar()
    {
        lock (_trava)
            _cancelar?.Cancel();
    }

    private async Task FazerAsync(Func<CancellationToken, Task> trabalho, CancellationToken cancelado)
    {
        try
        {
            await trabalho(cancelado);
        }
        catch (OperationCanceledException)
        {
            // a pessoa cancelou
        }
        catch (Exception e)      // qualquer uma: sem o motivo, a tela só pararia
        {
            Erro = e is InvalidDataException ? e.Message : e is HttpRequestException { StatusCode: null } ? "Sem internet. O que já veio está guardado: continue quando ela voltar" : $"O download parou: {e.Message}";
        }
        finally
        {
            lock (_trava)
            {
                _conferindo = _semInternet = false;
                _cancelar = null;
            }
        }
    }

    // A última versão aprovada de um projeto do GitHub e o arquivo dela, com o SHA-256 que o próprio GitHub informa
    private async Task<(Arquivo Arquivo, string Versao)> UltimaVersaoAsync(string projeto, string nome, CancellationToken cancelado)
    {
        var versao = JsonNode.Parse(await InsistirAsync(() => ComPrazoAsync(async prazo =>
        {
            using var resposta = await _http.GetAsync($"https://api.github.com/repos/{projeto}/releases/latest", prazo);
            return resposta.StatusCode == HttpStatusCode.NotFound ? throw new InvalidDataException("Ainda não há versão publicada")
                : await resposta.EnsureSuccessStatusCode().Content.ReadAsStringAsync(prazo);
        }, cancelado), () => 0, cancelado))!;
        var anexo = versao["assets"]!.AsArray().FirstOrDefault(a => (string?)a?["name"] == nome);
        if (((string?)anexo?["digest"])?.Split("sha256:") is not ["", var sha256])
            throw new InvalidDataException($"A versão publicada não traz o arquivo {nome}");
        return (new((string)anexo!["browser_download_url"]!, sha256, (long)anexo["size"]!), (string)versao["tag_name"]!);
    }

    // ---------- o próprio aplicativo ----------

    private static string PastaDoAplicativo => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
    // Quem vem do Neutrino Desktop continua com o nome de arquivo antigo, e os atalhos dele seguem valendo
    private static string Programa => Environment.ProcessPath!;
    private static string? AppImage => Environment.GetEnvironmentVariable("APPIMAGE");

    /// <summary>O programa publicado sabe se trocar; rodando do código, não.</summary>
    public static bool TrocaOAplicativo => OperatingSystem.IsWindows() ? typeof(Baixador).Assembly.Location == "" : AppImage is not null;

    /// <summary>O aplicativo novo já está no lugar: falta fechar e abrir.</summary>
    public bool Reiniciar { get; private set; }

    /// <summary>Abre o aplicativo novo, que espera este fechar.</summary>
    public static void AbrirONovo() => Process.Start(new ProcessStartInfo(AppImage ?? Programa)
    {
        ArgumentList = { "--depois-de", Environment.ProcessId.ToString() },
    });

    [DllImport("shell32.dll")] private static extern void SHChangeNotify(int evento, uint opcoes, nint item, nint outro);

    /// <summary>Apaga o que sobrou da última atualização; o ".anterior" do motor, que fica em outra pasta, continua.</summary>
    public static void ApagarOAnterior()
    {
        if (!TrocaOAplicativo || !OperatingSystem.IsWindows())
            return;
        string[] antigos = Directory.GetFiles(PastaDoAplicativo, "*.anterior");
        // O Windows guarda o ícone pelo nome do arquivo, e mostraria o da versão anterior
        if (antigos.Length > 0)
            SHChangeNotify(0x08000000, 0, 0, 0);
        foreach (string antigo in antigos)
        {
            try
            {
                File.Delete(antigo);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // ainda em uso: fica para a próxima vez
            }
        }
    }

    // Um programa aberto não pode ser apagado, mas pode mudar de nome: o antigo fica como ".anterior"
    private async Task BaixarAplicativoAsync(CancellationToken cancelado)
    {
        bool windows = OperatingSystem.IsWindows();
        var (arquivo, versao) = await UltimaVersaoAsync(Atualizacoes.ProjetoDoAplicativo, windows ? "DevJR-windows.zip" : "DevJR-x86_64.AppImage", cancelado);
        if (!windows)
        {
            string novo = await BaixarArquivoAsync(arquivo, AppImage! + "." + versao, cancelado);
            File.SetUnixFileMode(novo, File.GetUnixFileMode(AppImage!));
            File.Move(novo, AppImage!, overwrite: true);
            Reiniciar = true;
            return;
        }
        string pasta = Path.Combine(PastaDoAplicativo, "atualizacao");
        string pacote = await BaixarArquivoAsync(arquivo, Path.Combine(pasta, versao), cancelado), aberto = Path.Combine(pasta, "novo");
        if (Directory.Exists(aberto))
            Directory.Delete(aberto, recursive: true);
        ZipFile.ExtractToDirectory(pacote, aberto);
        string raiz = Path.GetDirectoryName(Directory.EnumerateFiles(aberto, "DevJR.exe", SearchOption.AllDirectories).First())!;
        foreach (string vindo in Directory.EnumerateFiles(raiz, "*", SearchOption.AllDirectories))
        {
            string nome = Path.GetRelativePath(raiz, vindo), destino = nome == "DevJR.exe" ? Programa : Path.Combine(PastaDoAplicativo, nome);
            Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
            if (File.Exists(destino))
                File.Move(destino, destino + ".anterior", overwrite: true);
            File.Move(vindo, destino);
        }
        Directory.Delete(pasta, recursive: true);
        Reiniciar = true;
    }

    private async Task BaixarMotorAsync(CancellationToken cancelado)
    {
        var motor = _config.Motor;
        var (arquivo, versao) = await UltimaVersaoAsync(motor.Projeto, OperatingSystem.IsWindows() ? motor.ArquivoWindows : motor.ArquivoLinux, cancelado);
        string destino = _config.Preencher(motor.Programa);
        string novo = await BaixarArquivoAsync(arquivo, destino, cancelado);
        await _motor.EsperarLivreAsync(cancelado);
        await _motor.DesligarAsync();   // não dá para trocar um programa aberto
        if (File.Exists(destino))
            File.Move(destino, destino + ".anterior", overwrite: true);
        File.Move(novo, destino);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(destino, File.GetUnixFileMode(destino) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
        if (_config.Componentes.Find(c => c.Origem == "github-versoes" && c.Projeto == motor.Projeto) is { } componente)
            componente.Instalada = versao;
        _config.Salvar();
    }

    private Task BaixarModeloAsync(CancellationToken cancelado) => BaixarDoHuggingFaceAsync(_config.Modelo.Projeto, _config.ModeloFaltando, cancelado);

    // O motor abre com ele na próxima pergunta (Motor.PrepararParaAsync)
    private Task BaixarAuxiliarAsync(CancellationToken cancelado) => BaixarDoHuggingFaceAsync(Configuracao.ProjetoDoAuxiliar, [Configuracao.NomeDoAuxiliar], cancelado);

    private async Task BaixarDoHuggingFaceAsync(string projeto, List<string> nomes, CancellationToken cancelado)
    {
        var lista = JsonNode.Parse(await InsistirAsync(() => ComPrazoAsync(prazo => _http.GetStringAsync($"https://huggingface.co/api/models/{projeto}/tree/main", prazo), cancelado), () => 0, cancelado))!.AsArray();
        foreach (string nome in nomes)
        {
            var dados = lista.FirstOrDefault(a => (string?)a?["path"] == nome)?["lfs"] ?? throw new InvalidDataException($"O arquivo {nome} não está mais no Hugging Face");
            string destino = Path.Combine(_config.PastaDoModelo, nome);
            (_baixado, _total) = (0, 0);
            File.Move(await BaixarArquivoAsync(new($"https://huggingface.co/{projeto}/resolve/main/{nome}", (string)dados["oid"]!, (long)dados["size"]!), destino, cancelado), destino, overwrite: true);
        }
    }

    // Mesma conta do tools/fetch_vision.py do motor: lê o índice do modelo, baixa só as partes "model.visual." e monta um arquivo com elas
    private async Task BaixarFotosAsync(CancellationToken cancelado)
    {
        long indiceEm = 8 + BitConverter.ToInt64(await LerPedacoAsync(0, 8, cancelado));
        var partes = JsonNode.Parse(await LerPedacoAsync(8, indiceEm, cancelado))!.AsObject()
            .Where(p => p.Key.StartsWith("model.visual.", StringComparison.Ordinal))
            .Select(p => (Nome: p.Key, Dados: p.Value!, De: (long)p.Value!["data_offsets"]![0]!, Ate: (long)p.Value!["data_offsets"]![1]!))
            .OrderBy(p => p.De).ToList();
        long inicio = partes[0].De, tamanho = partes[^1].Ate - inicio;
        string indice = "{" + string.Join(',', partes.Select(p =>
            $"\"{p.Nome}\":{{\"dtype\":{p.Dados["dtype"]!.ToJsonString()},\"shape\":{p.Dados["shape"]!.ToJsonString()},\"data_offsets\":[{p.De - inicio},{p.Ate - inicio}]}}")) + "}";
        indice = indice.PadRight((indice.Length + 7) / 8 * 8);
        byte[] cabeca = [.. BitConverter.GetBytes((long)indice.Length), .. Encoding.ASCII.GetBytes(indice)];
        string novo = await BaixarArquivoAsync(new(LinkDasFotos, Sha256DasFotos, cabeca.Length + tamanho, cabeca, indiceEm + inicio), _config.LeitorDeFotos, cancelado);
        File.Move(novo, _config.LeitorDeFotos, overwrite: true);
        await _motor.EsperarLivreAsync(cancelado);
        await _motor.DesligarAsync();   // na próxima vez ele abre já com o leitor
    }

    private Task<byte[]> LerPedacoAsync(long de, long ate, CancellationToken cancelado) => InsistirAsync(() => ComPrazoAsync(async prazo =>
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Get, LinkDasFotos);
        pedido.Headers.Range = new RangeHeaderValue(de, ate - 1);
        using var resposta = await _http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, prazo);
        if (resposta.StatusCode != HttpStatusCode.PartialContent)
            throw new InvalidDataException("O site não entregou o leitor de fotos");
        return await resposta.Content.ReadAsByteArrayAsync(prazo);
    }, cancelado), () => 0, cancelado);

    // Trinta segundos sem resposta valem como internet caída
    private static async Task<T> ComPrazoAsync<T>(Func<CancellationToken, Task<T>> pedir, CancellationToken cancelado)
    {
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(cancelado);
        prazo.CancelAfter(SemResposta);
        try
        {
            return await pedir(prazo.Token);
        }
        catch (OperationCanceledException) when (!cancelado.IsCancellationRequested)
        {
            throw new TimeoutException();
        }
    }

    // São gigabytes: se a internet cai no meio, espera e continua de onde parou. Desiste depois de 5 minutos sem receber nada
    private Task<string> BaixarArquivoAsync(Arquivo arquivo, string destino, CancellationToken cancelado) =>
        InsistirAsync(() => BaixarUmaVezAsync(arquivo, destino, cancelado), () => File.Exists(destino + ".parte") ? new FileInfo(destino + ".parte").Length : 0, cancelado);

    private async Task<T> InsistirAsync<T>(Func<Task<T>> tentar, Func<long> quantoTem, CancellationToken cancelado)
    {
        var parado = Stopwatch.StartNew();
        for (long antes = -1; ;)
            try
            {
                T veio = await tentar();
                _semInternet = false;
                return veio;
            }
            catch (Exception e) when (e is HttpRequestException { StatusCode: null or >= HttpStatusCode.InternalServerError } or HttpIOException or TimeoutException || e is IOException && e.InnerException is System.Net.Sockets.SocketException)
            {
                long tem = quantoTem();
                if (tem != antes)
                    parado.Restart();
                else if (parado.Elapsed > TimeSpan.FromMinutes(5))
                    throw new InvalidDataException("A internet caiu. O que já veio está guardado: continue quando ela voltar");
                antes = tem;
                _semInternet = true;
                await Task.Delay(TimeSpan.FromSeconds(3), cancelado);
            }
    }

    /// <summary>Baixa para um arquivo .parte ao lado do destino, continuando de onde parou, e confere. Devolve o caminho dele.</summary>
    private async Task<string> BaixarUmaVezAsync(Arquivo arquivo, string destino, CancellationToken cancelado)
    {
        string pasta = Path.GetDirectoryName(destino)!, parte = destino + ".parte";
        Directory.CreateDirectory(pasta);
        long jaTem = File.Exists(parte) ? new FileInfo(parte).Length : 0;
        if (jaTem > arquivo.Tamanho)      // sobra de outra versão
        {
            File.Delete(parte);
            jaTem = 0;
        }
        if (Livre(pasta) is >= 0 and var livre && livre < arquivo.Tamanho - jaTem + Folga)
            throw new InvalidDataException("Falta espaço no disco");
        (_baixado, _total) = (jaTem, arquivo.Tamanho);
        if (arquivo.Cabeca is { } cabeca && jaTem < cabeca.Length)
        {
            await File.WriteAllBytesAsync(parte, cabeca, cancelado);
            jaTem = cabeca.Length;
        }
        if (jaTem < arquivo.Tamanho)
        {
            long de = arquivo.Inicio + jaTem - (arquivo.Cabeca?.Length ?? 0);
            using var pedido = new HttpRequestMessage(HttpMethod.Get, arquivo.Link);
            pedido.Headers.Range = new RangeHeaderValue(de, arquivo.Cabeca is null ? null : de + arquivo.Tamanho - jaTem - 1);
            using var resposta = await ComPrazoAsync(prazo => _http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, prazo), cancelado);
            resposta.EnsureSuccessStatusCode();
            bool continua = resposta.StatusCode == HttpStatusCode.PartialContent;   // se o site não souber continuar, vem tudo de novo
            if (!continua && arquivo.Cabeca is not null)
                throw new InvalidDataException("O site não entregou o leitor de fotos");
            await using var saida = new FileStream(parte, continua ? FileMode.Append : FileMode.Create);
            _baixado = saida.Length;
            await using var chegando = await resposta.Content.ReadAsStreamAsync(cancelado);
            var pedaco = new byte[1 << 20];
            for (int lidos; (lidos = await ComPrazoAsync(prazo => chegando.ReadAsync(pedaco, prazo).AsTask(), cancelado)) > 0;)
            {
                _semInternet = false;
                await saida.WriteAsync(pedaco.AsMemory(0, lidos), cancelado);
                _baixado += lidos;
            }
            // Acabou antes da hora: sem isto, a conferência falharia e apagaria o que já veio
            if (_baixado < arquivo.Tamanho)
                throw new HttpIOException(HttpRequestError.ResponseEnded);
        }
        string conferido;
        _conferindo = true;
        await using (var leitura = File.OpenRead(parte))
            conferido = Convert.ToHexStringLower(await SHA256.HashDataAsync(leitura, cancelado));
        _conferindo = false;
        if (conferido == arquivo.Sha256)
            return parte;
        File.Delete(parte);
        throw new InvalidDataException("O arquivo baixado não confere com o publicado e foi apagado. Tente de novo");
    }
}
