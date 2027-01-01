using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NeutrinoDesktop;

/// <summary>Baixa o motor e o modelo, um por vez e só quando a pessoa pede. Nada é usado antes de o SHA-256 conferir.</summary>
public sealed class Baixador
{
    private const long Folga = 1L << 30;   // espaço que sobra no disco depois de baixar
    private readonly Configuracao _config;
    private readonly Motor _motor;
    private readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly Lock _trava = new();
    private CancellationTokenSource? _cancelar;
    private string _nome = "";
    private long _baixado, _total;

    public Baixador(Configuracao config, Motor motor)
    {
        _config = config;
        _motor = motor;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("neutrino-desktop");
    }

    private sealed record Arquivo(string Link, string Sha256, long Tamanho);

    /// <summary>"Modelo: 43%" durante um download; vazio quando não há nenhum.</summary>
    public string Andamento => _cancelar is null ? "" : _total == 0 ? $"{_nome}: começando" : $"{_nome}: {100 * _baixado / _total}%";

    /// <summary>Por que o último download parou; vazio se deu certo.</summary>
    public string Erro { get; private set; } = "";

    /// <summary>O que dá para baixar agora: o que falta e a versão nova do motor escolhido.</summary>
    public IEnumerable<object> Opcoes(Atualizacoes atualizacoes)
    {
        var motor = _config.Motor;
        if (motor.Projeto != "" && !File.Exists(_config.Preencher(motor.Programa)))
            yield return new { id = "motor", nome = "Baixar o motor" };
        else if (motor.Projeto != "" && atualizacoes.TemVersaoNova(motor.Projeto))
            yield return new { id = "motor", nome = "Atualizar o motor" };
        if (_config.ModeloFaltando.Count > 0)
            yield return new { id = "modelo", nome = "Baixar o modelo" };
    }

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
                _ => null,
            };
            if (trabalho is null)
                return "Este motor não tem download";
            _cancelar = new CancellationTokenSource();
            (_nome, _baixado, _total, Erro) = (id == "motor" ? "Motor" : "Modelo", 0, 0, "");
            _ = Task.Run(() => FazerAsync(trabalho, _cancelar.Token));
            return "";
        }
    }

    /// <summary>Para o download; o que já veio fica guardado e continua dali na próxima vez.</summary>
    public void Cancelar() => _cancelar?.Cancel();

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
        catch (Exception e) when (e is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            Erro = e is InvalidDataException ? e.Message : $"O download parou: {e.Message}";
        }
        finally
        {
            _cancelar = null;
        }
    }

    private async Task BaixarMotorAsync(CancellationToken cancelado)
    {
        var motor = _config.Motor;
        using var resposta = await _http.GetAsync($"https://api.github.com/repos/{motor.Projeto}/releases/latest", cancelado);
        if (resposta.StatusCode == HttpStatusCode.NotFound)
            throw new InvalidDataException("O motor ainda não tem versão publicada");
        var versao = JsonNode.Parse(await resposta.EnsureSuccessStatusCode().Content.ReadAsStringAsync(cancelado))!;
        string nome = OperatingSystem.IsWindows() ? motor.ArquivoWindows : motor.ArquivoLinux;
        var anexo = versao["assets"]!.AsArray().FirstOrDefault(a => (string?)a?["name"] == nome);
        if (((string?)anexo?["digest"])?.Split("sha256:") is not ["", var sha256])
            throw new InvalidDataException($"A versão publicada não traz o arquivo {nome}");

        string destino = _config.Preencher(motor.Programa);
        string novo = await BaixarArquivoAsync(new((string)anexo!["browser_download_url"]!, sha256, (long)anexo["size"]!), destino, cancelado);
        await _motor.DesligarAsync();   // não dá para trocar um programa aberto
        if (File.Exists(destino))
            File.Move(destino, destino + ".anterior", overwrite: true);
        File.Move(novo, destino);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(destino, File.GetUnixFileMode(destino) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
        if (_config.Componentes.Find(c => c.Origem == "github-versoes" && c.Projeto == motor.Projeto) is { } componente)
            componente.Instalada = (string)versao["tag_name"]!;
        _config.Salvar();
    }

    private async Task BaixarModeloAsync(CancellationToken cancelado)
    {
        string projeto = _config.Modelo.Projeto;
        var lista = JsonNode.Parse(await _http.GetStringAsync($"https://huggingface.co/api/models/{projeto}/tree/main", cancelado))!.AsArray();
        foreach (string nome in _config.ModeloFaltando)
        {
            var dados = lista.FirstOrDefault(a => (string?)a?["path"] == nome)?["lfs"] ?? throw new InvalidDataException($"O arquivo {nome} não está mais no Hugging Face");
            string destino = Path.Combine(_config.PastaDoModelo, nome);
            (_baixado, _total) = (0, 0);
            File.Move(await BaixarArquivoAsync(new($"https://huggingface.co/{projeto}/resolve/main/{nome}", (string)dados["oid"]!, (long)dados["size"]!), destino, cancelado), destino);
        }
    }

    /// <summary>Baixa para um arquivo .parte ao lado do destino, continuando de onde parou, e confere. Devolve o caminho dele.</summary>
    private async Task<string> BaixarArquivoAsync(Arquivo arquivo, string destino, CancellationToken cancelado)
    {
        string pasta = Path.GetDirectoryName(destino)!, parte = destino + ".parte";
        Directory.CreateDirectory(pasta);
        long jaTem = File.Exists(parte) ? new FileInfo(parte).Length : 0;
        if (new DriveInfo(Path.GetFullPath(pasta)).AvailableFreeSpace < arquivo.Tamanho - jaTem + Folga)
            throw new InvalidDataException("Falta espaço no disco");
        _total = arquivo.Tamanho;
        if (jaTem < arquivo.Tamanho)
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Get, arquivo.Link);
            pedido.Headers.Range = new RangeHeaderValue(jaTem, null);
            using var resposta = await _http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelado);
            resposta.EnsureSuccessStatusCode();
            bool continua = resposta.StatusCode == HttpStatusCode.PartialContent;   // se o site não souber continuar, vem tudo de novo
            await using var saida = new FileStream(parte, continua ? FileMode.Append : FileMode.Create);
            _baixado = saida.Length;
            await using var chegando = await resposta.Content.ReadAsStreamAsync(cancelado);
            var pedaco = new byte[1 << 20];
            for (int lidos; (lidos = await chegando.ReadAsync(pedaco, cancelado)) > 0;)
            {
                await saida.WriteAsync(pedaco.AsMemory(0, lidos), cancelado);
                _baixado += lidos;
            }
        }
        string conferido;
        await using (var leitura = File.OpenRead(parte))
            conferido = Convert.ToHexStringLower(await SHA256.HashDataAsync(leitura, cancelado));
        if (conferido == arquivo.Sha256)
            return parte;
        File.Delete(parte);
        throw new InvalidDataException("O arquivo baixado não confere com o publicado e foi apagado. Tente de novo");
    }
}
