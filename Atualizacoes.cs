using System.Text.Json;
using System.Text.Json.Nodes;

namespace NeutrinoDesktop;

/// <summary>Vê se saiu versão nova dos componentes. Só avisa: não baixa nem instala nada, e não manda dado nenhum da pessoa.</summary>
public sealed class Atualizacoes
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(12);
    private readonly Configuracao _config;
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly SemaphoreSlim _vez = new(1, 1);
    private Guardado _guardado = new();

    /// <summary>A última versão publicada de cada componente e a última que a pessoa já viu.</summary>
    private sealed class Guardado
    {
        public DateTime Quando { get; set; }
        public Dictionary<string, string> Publicadas { get; set; } = [];
        public Dictionary<string, string> Vistas { get; set; } = [];
    }

    private static string Arquivo => Path.Combine(Configuracao.Pasta, "atualizacoes.json");

    public Atualizacoes(Configuracao config)
    {
        _config = config;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("neutrino-desktop");   // o GitHub exige um nome de programa
        try
        {
            if (File.Exists(Arquivo))
                _guardado = JsonSerializer.Deserialize<Guardado>(File.ReadAllText(Arquivo)) ?? new();
        }
        catch (JsonException)
        {
            // arquivo estragado: verifica de novo
        }
        _ = VigiarAsync();
    }

    public object Situacao() => new
    {
        verificado = _guardado.Quando == default ? null : _guardado.Quando.ToLocalTime().ToString("dd/MM HH:mm"),
        itens = _config.Componentes.Select(c =>
        {
            string? publicada = _guardado.Publicadas.GetValueOrDefault(c.Nome);
            bool nova = publicada != null && publicada != c.Instalada;
            return new { nome = c.Nome, link = Link(c), nova, vista = nova && _guardado.Vistas.GetValueOrDefault(c.Nome) == publicada, conferida = publicada != null };
        }),
    };

    /// <summary>Saiu versão aprovada deste projeto, diferente da instalada?</summary>
    public bool TemVersaoNova(string projeto) => _config.Componentes.Exists(c => c.Origem == "github-versoes" && c.Projeto == projeto
        && _guardado.Publicadas.GetValueOrDefault(c.Nome) is { } publicada && publicada != c.Instalada);

    public void MarcarVistas()
    {
        _guardado.Vistas = new(_guardado.Publicadas);
        Salvar();
    }

    public async Task VerificarAsync()
    {
        await _vez.WaitAsync();
        try
        {
            bool alguma = false;
            foreach (var componente in _config.Componentes)
            {
                try
                {
                    if (await PublicadaAsync(componente) is not { } versao)
                        continue;
                    _guardado.Publicadas[componente.Nome] = versao;
                    alguma = true;
                }
                catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
                {
                    // sem internet ou o site mudou: fica o que já se sabia
                }
            }
            if (alguma)
            {
                _guardado.Quando = DateTime.UtcNow;
                Salvar();
            }
        }
        finally
        {
            _vez.Release();
        }
    }

    private async Task VigiarAsync()
    {
        while (true)
        {
            if (DateTime.UtcNow - _guardado.Quando > Intervalo)
                await VerificarAsync();
            await Task.Delay(TimeSpan.FromHours(1));
        }
    }

    private async Task<string?> PublicadaAsync(Componente c) => c.Origem switch
    {
        "github" => (string?)(await LerAsync($"https://api.github.com/repos/{c.Projeto}/commits/HEAD"))?["sha"],
        // A última versão aprovada: as de teste ficam de fora
        "github-versoes" => (string?)(await LerAsync($"https://api.github.com/repos/{c.Projeto}/releases/latest"))?["tag_name"],
        "pypi" => (string?)(await LerAsync($"https://pypi.org/pypi/{c.Projeto}/json"))?["info"]?["version"],
        // O SHA-256 do arquivo: muda só quando o próprio modelo muda, e não a cada acerto na página
        "huggingface" => (string?)(await LerAsync($"https://huggingface.co/api/models/{c.Projeto}/tree/main"))?.AsArray()
            .FirstOrDefault(a => (string?)a?["path"] == c.Arquivo)?["lfs"]?["oid"],
        _ => null,
    };

    private static string Link(Componente c) => c.Origem switch
    {
        "github" => $"https://github.com/{c.Projeto}/commits",
        "github-versoes" => $"https://github.com/{c.Projeto}/releases",
        "pypi" => $"https://pypi.org/project/{c.Projeto}/",
        _ => $"https://huggingface.co/{c.Projeto}/tree/main",
    };

    private async Task<JsonNode?> LerAsync(string endereco) => JsonNode.Parse(await _http.GetStringAsync(endereco));

    private void Salvar() => Configuracao.Gravar(Arquivo, JsonSerializer.Serialize(_guardado));
}
