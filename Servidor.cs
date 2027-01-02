using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace DevJR;

/// <summary>Entrega a tela, guarda as conversas e repassa os pedidos ao motor. Só atende este computador.</summary>
public sealed partial class Servidor(Configuracao config, Motor motor, Atualizacoes atualizacoes, Baixador baixador, Projeto projeto, Internet internet)
{
    private static readonly string Conversas = Path.Combine(Configuracao.Pasta, "conversas");
    private const int VezesDoPedido = 3;
    private readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan };
    private WebApplication? _app;

    /// <summary>Outra abertura do programa pediu para mostrar a janela.</summary>
    public event Action? MostrarPedido;

    /// <summary>As janelas do sistema, abertas pela janela do programa: escolher uma pasta e salvar um texto com o nome sugerido.</summary>
    public Func<Task<string?>> EscolherPasta { get; set; } = () => Task.FromResult<string?>(null);
    public Func<string, string, Task> SalvarTexto { get; set; } = (_, _) => Task.CompletedTask;

    /// <summary>A versão nova já foi aberta e espera esta janela fechar.</summary>
    public event Action? FecharPedido;

    public Action<int> MudarTamanho { get; set; } = _ => { };

    private sealed record MudancaDaIa(string? Escolhida, bool? PorChave, string? Chave, string? Modelo, string? Programa);
    private sealed record PedidoAoGitHub(string Pasta, string Projeto = "", string Ramo = "", string Topo = "");
    private sealed record Ajustes(int? Tamanho, List<string>? Desligados, string? Idioma, string? Memoria);
    private sealed record TamanhoDaConversa(int Tokens);
    private sealed record Texto(string Conteudo, string Nome = "");

    /// <summary>Lança IOException quando a porta já está em uso.</summary>
    public async Task AbrirAsync()
    {
        Directory.CreateDirectory(Conversas);
        var construtor = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory });
        construtor.Logging.ClearProviders();
        construtor.WebHost.ConfigureKestrel(k =>
        {
            k.Listen(IPAddress.Loopback, config.Porta);
            k.Limits.MaxRequestBodySize = 64 * 1024 * 1024;
        });
        var app = construtor.Build();
        app.Use((pedido, seguir) => Permitido(pedido.Request) ? seguir(pedido) : Recusar(pedido));
        app.Use((pedido, seguir) =>
        {
            pedido.Response.Headers.CacheControl = "no-store";
            // Outra página não pode mostrar o aplicativo dentro dela e enganar o clique da pessoa
            pedido.Response.Headers.XFrameOptions = "DENY";
            pedido.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'";
            return seguir(pedido);
        });

        // Já abre no idioma escolhido, sem mostrar o português antes
        app.MapGet("/", (HttpRequest pedido) =>
        {
            config.UsarIdiomaDoSistema(pedido.Headers.AcceptLanguage.ToString());
            using var tela = new StreamReader(typeof(Servidor).Assembly.GetManifestResourceStream("tela.html")!);
            return Results.Text(tela.ReadToEnd().Replace("<html lang=\"pt-BR\">", $"<html lang=\"{config.IdiomaDaTela}\">"), "text/html; charset=utf-8");
        });
        app.MapGet("/idiomas.js", () => Results.Stream(typeof(Servidor).Assembly.GetManifestResourceStream("idiomas.js")!, "text/javascript; charset=utf-8"));
        app.MapGet("/pessoa.js", () => Results.Stream(typeof(Servidor).Assembly.GetManifestResourceStream("pessoa.js")!, "text/javascript; charset=utf-8"));
        app.MapGet("/fontes/{nome}", (string nome) => nome.EndsWith(".woff2") && typeof(Servidor).Assembly.GetManifestResourceStream(nome) is { } fonte ? Results.Stream(fonte, "font/woff2") : Results.NotFound());
        app.MapPost("/api/mostrar", () =>
        {
            MostrarPedido?.Invoke();
            return Resposta("");
        });

        app.MapGet("/api/estado", async () =>
        {
            var (estado, motivo, placa) = await motor.EstadoAsync();
            return new { estado, motivo, usada_mb = placa.UsadaMb, total_mb = placa.TotalMb, uso = placa.Uso, graus = placa.Graus, placa = placa.Modelo, motor = config.Motor.Nome, preparar = config.FaltaPreparar, contexto = motor.Contexto(placa), escreve = await motor.EscrevendoAsync(), fotos = config.LeFotos, resfriando = motor.Calor.Resfriando, baixando = baixador.Andamento, erro_do_download = baixador.Erro, reiniciar = baixador.Reiniciar };
        });
        app.MapPost("/api/ligar", async () => Resposta(await motor.LigarAsync()));
        app.MapPost("/api/preparar", async (TamanhoDaConversa conversa) =>
        {
            await motor.PrepararParaAsync(conversa.Tokens);
            return Resposta("");
        });
        app.MapPost("/api/continuar", () =>
        {
            motor.Calor.Continuar();
            return Resposta("");
        });
        app.MapPost("/api/desligar", async () =>
        {
            await motor.DesligarAsync();
            return Resposta("");
        });
        app.MapGet("/api/motores", () => new { pessoa = config.Pessoa, escolhido = config.Motor.Nome, lista = config.Motores.Select(m => new { nome = m.Nome, descricao = config.DescricaoDe(m) }) });
        app.MapPost("/api/motores/{nome}", EscolherMotorAsync);

        app.MapGet("/api/diagnostico", async () => new { texto = await motor.DiagnosticoAsync() });

        app.MapGet("/api/downloads", () => baixador.Situacao(atualizacoes));
        // Quem já tem o modelo aponta a pasta dele, e não baixa de novo
        app.MapPost("/api/downloads/pasta", async () =>
        {
            if (baixador.Andamento != "")
                return Resposta("Espere o download terminar");
            if (await EscolherPasta() is { } pasta && pasta != config.PastaDoModelo)
            {
                if (baixador.Andamento != "")      // começou enquanto a pessoa escolhia
                    return Resposta("Espere o download terminar");
                config.Modelo.Pasta = pasta;
                config.Salvar();
                await motor.DesligarAsync();      // na próxima pergunta ele abre com o da pasta nova
            }
            return Resposta("");
        });
        app.MapPost("/api/downloads/cancelar", () =>
        {
            baixador.Cancelar();
            return Resposta("");
        });
        app.MapPost("/api/downloads/{id}", (string id) => Resposta(baixador.Comecar(id)));

        app.MapGet("/api/atualizacoes", atualizacoes.Situacao);
        app.MapPost("/api/atualizacoes/verificar", async () =>
        {
            await atualizacoes.VerificarAsync();
            return atualizacoes.Situacao();
        });
        app.MapPost("/api/atualizacoes/vistas", () =>
        {
            atualizacoes.MarcarVistas();
            return atualizacoes.Situacao();
        });

        app.MapGet("/api/conversas", ListarAsync);
        app.MapPost("/api/conversas/{id}", GravarAsync);
        app.MapDelete("/api/conversas/{id}", Apagar);
        app.MapPost("/v1/chat/completions", ConversarAsync);

        app.MapGet("/api/instrucoes", () => new { texto = config.Instrucoes });
        app.MapPost("/api/instrucoes", (Texto texto) =>
        {
            config.Instrucoes = texto.Conteudo.Trim();
            config.Salvar();
            return Resposta("");
        });
        var ias = new OutrasIas(config);
        app.MapGet("/api/ias", ias.Situacao);
        app.MapPost("/api/ias", (MudancaDaIa m) => Resposta(ias.Mudar(m.Escolhida, m.PorChave, m.Chave, m.Modelo, m.Programa)));
        app.MapPost("/api/ias/perguntar", (Texto texto, CancellationToken cancelado) => ias.PerguntarAsync(texto.Conteudo, cancelado));
        app.MapGet("/api/ajustes", () => new { tamanho = config.Tamanho, tamanhos = ZoomDaTela.Tamanhos, desligados = config.Desligados, idioma = config.Idioma, idiomaDaTela = config.IdiomaDaTela, memoria = config.EscolheMemoria ? config.Memoria : null });
        app.MapPost("/api/ajustes", (Ajustes novos) =>
        {
            if (novos.Tamanho is { } pedido && !ZoomDaTela.Tamanhos.Contains(pedido))
                return Resposta("Tamanho desconhecido");
            if (novos.Idioma is { Length: > 0 } idioma && !Configuracao.Idiomas.Contains(idioma))
                return Resposta("Idioma desconhecido");
            if (novos.Memoria is { Length: > 0 } memoria && !Configuracao.Memorias.Contains(memoria))
                return Resposta("Escolha desconhecida");
            config.Memoria = novos.Memoria ?? config.Memoria;
            config.Idioma = novos.Idioma ?? config.Idioma;
            config.Tamanho = novos.Tamanho ?? config.Tamanho;
            config.Desligados = novos.Desligados ?? config.Desligados;
            config.Salvar();
            if (!config.PausarNoCalor)
                motor.Calor.Continuar();
            MudarTamanho(config.Tamanho);
            return Resposta("");
        });
        var silencioso = new ModoSilencioso();
        app.MapGet("/api/silencioso", () => new { ligado = silencioso.Ligado });
        app.MapPost("/api/silencioso/{ligar:bool}", async (bool ligar) => Resposta(await silencioso.MudarAsync(ligar)));
        // O caderno muda por dois caminhos (a pessoa e o fim de um pedido): um de cada vez, e nunca durante uma gravação
        app.MapGet("/api/licoes", () => new { texto = Licoes.Mostrar(config.Licoes) });
        app.MapPost("/api/licoes", (Texto texto) =>
        {
            lock (config)
            {
                var (caderno, errada) = Licoes.Ler(config.Licoes, texto.Conteudo);
                if (errada != "")
                    return Resposta($"Cada linha é: peso tipo: lição. Confira \"{errada[..Math.Min(errada.Length, 60)]}\".");
                config.Licoes.Clear();
                config.Licoes.AddRange(caderno);
                config.Salvar();
                return Resposta("");
            }
        });
        app.MapGet("/api/licoes/{tipo}", (string tipo) => { lock (config) return new { texto = Licoes.ParaOModelo(config.Licoes, tipo) }; });
        app.MapPost("/api/licoes/{tipo}/aconteceu", (string tipo, Texto texto) =>
        {
            lock (config)
            {
                var novos = Licoes.Aconteceu(config.Licoes, tipo, texto.Conteudo);
                config.Salvar();
                return new { novos };
            }
        });
        app.MapPost("/api/licoes/{tipo}/do-erro", (string tipo, Texto texto) => { lock (config) return new { licoes = Licoes.DosErros(config.Licoes, tipo, texto.Conteudo) }; });
        app.MapPost("/api/licoes/{tipo}/nota", (string tipo, NotaDasLicoes nota) =>
        {
            lock (config)
            {
                Licoes.DarNota(config.Licoes, tipo, nota);
                config.Salvar();
                return Resposta("");
            }
        });
        app.MapPost("/api/licoes/{tipo}/anotar", (string tipo, Licao nova) =>
        {
            lock (config)
            {
                nova.Tipo = tipo;
                bool anotou = Licoes.Anotar(config.Licoes, nova);
                if (anotou)
                    config.Salvar();
                return new { ok = anotou };
            }
        });
        app.MapGet("/api/sites", () => new { texto = string.Join('\n', config.SitesConfiaveis) });
        app.MapPost("/api/sites", (Texto texto) =>
        {
            var (sites, errada) = SitesConfiaveis.Ler(texto.Conteudo);
            if (errada != "")
                return Resposta($"\"{errada}\" não é um site.");
            config.SitesConfiaveis = sites;
            config.Salvar();
            return Resposta("");
        });
        app.MapPost("/api/documento", async (HttpRequest pedido, string nome, int letras) =>
        {
            using var dados = new MemoryStream();
            await pedido.Body.CopyToAsync(dados);
            return LeitorDoOffice.Serve(nome) ? LeitorDoOffice.Ler(dados.ToArray(), letras) : LeitorDePdf.Ler(dados.ToArray(), letras);
        });
        app.MapPost("/api/exportar", async (Texto texto) =>
        {
            await SalvarTexto(texto.Nome, texto.Conteudo);
            return Resposta("");
        });

        app.MapPost("/api/reiniciar", () =>
        {
            if (!baixador.Reiniciar)
                return Resposta("Não há versão nova instalada");
            Baixador.AbrirONovo();
            FecharPedido?.Invoke();
            return Resposta("");
        });
        app.MapPost("/api/internet/erro", (Texto texto, CancellationToken cancelado) => internet.PesquisarErroAsync(texto.Conteudo, [.. config.SitesConfiaveis], cancelado));
        app.MapPost("/api/internet/{nome}", (string nome, Texto texto, CancellationToken cancelado) => internet.FazerAsync(nome, texto.Conteudo, cancelado));

        app.MapGet("/api/pastas", () => new { pastas = config.Pastas });
        app.MapPost("/api/pastas/escolher", async () => new { pasta = await EscolherPasta() is { } caminho ? projeto.Incluir(caminho) : null });
        app.MapPost("/api/pastas/conferencia", (PastaDeProjeto pasta) => Resposta(projeto.MudarConferencia(pasta) ? "" : "Pasta desconhecida"));
        app.MapPost("/api/github/baixar", async (Texto texto, CancellationToken cancelado) =>
        {
            var (motivo, pasta) = await projeto.BaixarDoGitHubAsync(texto.Conteudo, PastaParaBaixar, cancelado);
            return new { ok = motivo == "", motivo, pasta };
        });
        app.MapPost("/api/github/ver", (PedidoAoGitHub p, CancellationToken cancelado) => projeto.VerEnvioAsync(p.Pasta, p.Projeto, cancelado));
        app.MapPost("/api/github/enviar", (PedidoAoGitHub p, CancellationToken cancelado) => projeto.EnviarAoGitHubAsync(p.Pasta, p.Projeto, p.Ramo, p.Topo, cancelado));
        app.MapPost("/api/projeto/{nome}", (string nome, AcaoNoProjeto acao, CancellationToken cancelado) => projeto.FazerAsync(nome, acao, cancelado));

        await app.StartAsync();
        _app = app;
    }

    public async Task FecharAsync()
    {
        if (_app is null)
            return;
        using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        await _app.StopAsync(prazo.Token);
    }

    // Outro site aberto no navegador não pode ligar o modelo nem ler as conversas
    private bool Permitido(HttpRequest pedido)
    {
        string[] enderecos = [$"127.0.0.1:{config.Porta}", $"localhost:{config.Porta}"];
        string origem = pedido.Headers.Origin.ToString();
        // O navegador diz de onde veio o pedido mesmo quando não manda a origem, como numa imagem ou num link
        if (pedido.Headers["Sec-Fetch-Site"].ToString() is not ("" or "same-origin" or "none"))
            return false;
        return enderecos.Contains(pedido.Host.Value) && (origem == "" || enderecos.Any(e => origem == "http://" + e));
    }

    private static Task Recusar(HttpContext pedido)
    {
        pedido.Response.StatusCode = StatusCodes.Status403Forbidden;
        return pedido.Response.WriteAsJsonAsync(new { ok = false, motivo = "origem recusada" });
    }

    private Task<string?> PastaParaBaixar()
    {
#if DEBUG
        if (Environment.GetEnvironmentVariable("NEUTRINO_GITHUB_FALSO") is { } falsa)
            return Task.FromResult<string?>(falsa);
#endif
        return EscolherPasta();
    }

    private static IResult Resposta(string motivo, int codigo = 200) => Results.Json(new { ok = motivo == "", motivo }, statusCode: codigo);

    private async Task<IResult> EscolherMotorAsync(string nome)
    {
        if (!config.Motores.Exists(m => m.Nome == nome))
            return Resposta("Motor desconhecido", 404);
        if (nome == config.Motor.Nome)
            return Resposta("");
        bool estavaLigado = motor.Pronto;
        await motor.DesligarAsync();
        config.MotorEscolhido = nome;
        config.Salvar();
        return Resposta(estavaLigado ? await motor.LigarAsync() : "");
    }

    // ---------- conversas ----------

    [GeneratedRegex("^[A-Za-z0-9_-]{1,80}$")]
    private static partial Regex IdValido();

    private static string? ArquivoDa(string id) => IdValido().IsMatch(id) ? Path.Combine(Conversas, id + ".json") : null;

    private static async Task<object> ListarAsync()
    {
        var conversas = new List<(double Quando, JsonNode Conversa)>();
        foreach (string arquivo in Directory.GetFiles(Conversas, "*.json"))
        {
            try
            {
                if (JsonNode.Parse(await File.ReadAllTextAsync(arquivo)) is JsonObject conversa)
                {
                    conversa["quando"] ??= new DateTimeOffset(File.GetLastWriteTimeUtc(arquivo)).ToUnixTimeMilliseconds();
                    conversas.Add((double.Parse(conversa["quando"]!.ToString()), conversa));
                }
            }
            catch (Exception e) when (e is IOException or FormatException or System.Text.Json.JsonException)
            {
                // uma conversa estragada não esconde as outras
            }
        }
        return new { conversas = conversas.OrderByDescending(c => c.Quando).Select(c => c.Conversa) };
    }

    private static async Task<IResult> GravarAsync(string id, HttpRequest pedido)
    {
        if (ArquivoDa(id) is not { } arquivo)
            return Resposta("nome inválido", 404);
        string texto = await new StreamReader(pedido.Body).ReadToEndAsync();
        try
        {
            JsonNode.Parse(texto);
        }
        catch (System.Text.Json.JsonException)
        {
            return Resposta("conversa inválida", 400);
        }
        Configuracao.Gravar(arquivo, texto);
        return Resposta("");
    }

    private static IResult Apagar(string id)
    {
        if (ArquivoDa(id) is not { } arquivo)
            return Resposta("nome inválido", 404);
        File.Delete(arquivo);
        return Resposta("");
    }

    // ---------- pedidos ao modelo ----------

    private async Task ConversarAsync(HttpContext contexto)
    {
        if (!motor.Pronto)
        {
            await Resposta("O DevJR está desligado", 503).ExecuteAsync(contexto);
            return;
        }
        var cancelado = contexto.RequestAborted;   // a pessoa clicou em Parar: o motor para de escrever
        try
        {
            // Lido inteiro antes: o motor só aceita pedido com o tamanho declarado
            using var corpo = new MemoryStream();
            await contexto.Request.Body.CopyToAsync(corpo, cancelado);
            using var resposta = await PedirAoMotorAsync(corpo.ToArray(), cancelado);
            contexto.Response.StatusCode = (int)resposta.StatusCode;
            contexto.Response.ContentType = resposta.Content.Headers.ContentType?.ToString();
            await using var chegando = await resposta.Content.ReadAsStreamAsync(cancelado);
            var pedaco = new byte[16 * 1024];
            for (int lidos; (lidos = await chegando.ReadAsync(pedaco, cancelado)) > 0;)
            {
                await contexto.Response.Body.WriteAsync(pedaco.AsMemory(0, lidos), cancelado);
                await contexto.Response.Body.FlushAsync(cancelado);
            }
        }
        catch (OperationCanceledException)
        {
            // parado pela pessoa
        }
        catch (Exception e) when (e is HttpRequestException or IOException && !contexto.Response.HasStarted)
        {
            await Resposta($"O motor não respondeu ({e.InnerException?.Message ?? e.Message})", 502).ExecuteAsync(contexto);
        }
    }

    // Uma ligação com o motor pode cair antes da resposta: sem tentar de novo, um trabalho comprido na pasta se perdia inteiro
    private async Task<HttpResponseMessage> PedirAoMotorAsync(byte[] corpo, CancellationToken cancelado)
    {
        for (int vez = 1; ; vez++)
        {
            await motor.Calor.EsperarAsync(cancelado);
            using var pedido = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{config.PortaDoMotor}/v1/chat/completions") { Content = new ByteArrayContent(corpo) };
            pedido.Content.Headers.ContentType = new("application/json");
            try
            {
                return await _http.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelado);
            }
            catch (HttpRequestException) when (vez < VezesDoPedido && motor.Pronto)
            {
                await Task.Delay(1000, cancelado);
            }
        }
    }
}
