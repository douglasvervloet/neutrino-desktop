using System.Text.Encodings.Web;
using System.Text.Json;

namespace DevJR;

/// <summary>Um motor que o aplicativo sabe abrir. Nos argumentos e no ambiente valem {pasta}, {modelo}, {porta}, {contexto} e {kv}.</summary>
public sealed class MotorConfigurado
{
    public string Nome { get; set; } = "";

    /// <summary>Para que serve, em poucas palavras, na tela de escolha. Vazia: a dos motores conhecidos.</summary>
    public string Descricao { get; set; } = "";
    public string Programa { get; set; } = "";
    public List<string> Argumentos { get; set; } = [];
    public Dictionary<string, string> Ambiente { get; set; } = [];

    /// <summary>De onde o aplicativo baixa o motor: o projeto no GitHub e o nome do arquivo em cada sistema. Vazio: não baixa.</summary>
    public string Projeto { get; set; } = "";
    public string ArquivoWindows { get; set; } = "";
    public string ArquivoLinux { get; set; } = "";
}

/// <summary>Os arquivos do modelo no Hugging Face e a pasta onde ficam.</summary>
public sealed class ModeloConfigurado
{
    public string Projeto { get; set; } = "FermionResearch/Neutrino-2";
    public string Pasta { get; set; } = Path.Combine("{pasta}", "modelo");
    public List<string> Arquivos { get; set; } = [];
}

/// <summary>De onde vem um componente e qual versão está instalada. Origem: github (último commit), github-versoes, huggingface (arquivo) ou pypi.</summary>
public sealed class Componente
{
    public string Nome { get; set; } = "";
    public string Origem { get; set; } = "";
    public string Projeto { get; set; } = "";
    public string Arquivo { get; set; } = "";
    public string Instalada { get; set; } = "";
}

/// <summary>O neutrino.json, ao lado do executável. Sem ele, valem os padrões daqui.</summary>
public sealed class Configuracao
{
    private static readonly JsonSerializerOptions Opcoes = new() { WriteIndented = true, IgnoreReadOnlyProperties = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>O nome na saudação; vazio, a saudação fica sem nome.</summary>
    public string Pessoa { get; set; } = "";
    /// <summary>Vale para toda conversa: vai ao modelo antes da primeira pergunta.</summary>
    public string Instrucoes { get; set; } = "";

    /// <summary>O tamanho da tela, em %: um dos de <see cref="ZoomDaTela.Tamanhos"/>.</summary>
    public int Tamanho { get; set; } = 100;
    /// <summary>O que a pessoa desligou nas Configurações, pelo nome que a tela dá (a lista RECURSOS). Guarda o desligado: um recurso novo já nasce ligado.</summary>
    public List<string> Desligados { get; set; } = [];
    /// <summary>Parar o motor enquanto a placa está quente demais (<see cref="GuardaTermico"/>).</summary>
    public bool PausarNoCalor => !Desligados.Contains("calor");

    /// <summary>O que fazer com a memória que sobra na placa: "velocidade", "contexto" ou, vazio, o que a conversa pedir.</summary>
    public string Memoria { get; set; } = "";
    public static readonly string[] Memorias = ["velocidade", "contexto"];

    /// <summary>O idioma da tela: "pt-BR", "en" ou "es"; vazio, o do sistema.</summary>
    public string Idioma { get; set; } = "";

    public static readonly string[] Idiomas = ["pt-BR", "en", "es"];

    private string _idiomaDoSistema = "pt-BR";

    public string IdiomaDaTela => Idioma != "" ? Idioma : _idiomaDoSistema;

    /// <summary>O do sistema vem da janela ("pt-BR,pt;q=0.9,en"): o aplicativo é compilado sem os dados de idioma do .NET e não saberia.</summary>
    public void UsarIdiomaDoSistema(string preferidos)
    {
        if (preferidos.Length >= 2)
            _idiomaDoSistema = preferidos[..2].ToLowerInvariant() switch { "pt" => "pt-BR", "es" => "es", _ => "en" };
    }

    /// <summary>Um texto das janelas do sistema, que o idiomas.js não alcança.</summary>
    public string NoIdioma(string portugues, string ingles, string espanhol) => IdiomaDaTela switch { "en" => ingles, "es" => espanhol, _ => portugues };

    /// <summary>A IA de fora que ajuda quando o Neutrino trava (<see cref="OutrasIas"/>); vazio, nenhuma.</summary>
    public string OutraIa { get; set; } = "";
    public bool IaPorChave { get; set; }
    public Dictionary<string, string> ModelosDasIas { get; set; } = [];
    public Dictionary<string, string> ProgramasDasIas { get; set; } = [];

    /// <summary>As pastas em que o modelo pode programar.</summary>
    public List<PastaDeProjeto> Pastas { get; set; } = [];
    public List<Licao> Licoes { get; set; } = [];

    public List<string> SitesConfiaveis { get; set; } = DevJR.SitesConfiaveis.Padrao();
    public int Porta { get; set; } = 8100;
    public int PortaDoMotor { get; set; } = 8098;

    /// <summary>Tokens da conversa, fixos; 0 escolhe pela memória da placa (<see cref="AjusteDaPlaca"/>).</summary>
    public int Contexto { get; set; }
    public ModeloConfigurado Modelo { get; set; } = new();
    public string MotorEscolhido { get; set; } = "";
    public List<MotorConfigurado> Motores { get; set; } = [];
    public List<Componente> Componentes { get; set; } = [];

    /// <summary>A pasta dos dados: a do executável ou, no Linux, a do AppImage (por dentro ele é só leitura).</summary>
    public static string Pasta { get; } = Environment.GetEnvironmentVariable("NEUTRINO_PASTA")
        ?? Path.GetDirectoryName(Environment.GetEnvironmentVariable("APPIMAGE"))
        ?? AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    private static string Arquivo => Path.Combine(Pasta, "neutrino.json");

    public string DescricaoDe(MotorConfigurado motor) => motor.Descricao != "" ? motor.Descricao
        : motor.Projeto == ProjetoDoMotor ? "Feito para placas RTX 30. O mais rápido nelas, lê fotos e ajusta a memória"
        : Path.GetFileNameWithoutExtension(motor.Programa).Equals("fermion", StringComparison.OrdinalIgnoreCase) ? "O programa original dos criadores do Neutrino. Serve de reserva, sem fotos"
        : Path.GetFileName(motor.Programa);

    public MotorConfigurado Motor => Motores.Find(m => m.Nome == MotorEscolhido) ?? Motores[0];

    public string PastaDoModelo => Modelo.Pasta.Replace("{pasta}", Pasta);
    public List<string> ModeloFaltando => Modelo.Arquivos.FindAll(a => !File.Exists(Path.Combine(PastaDoModelo, a)));

    /// <summary>Sem o motor ou o modelo não há conversa. Um motor que a pessoa configurou por conta própria não se baixa daqui.</summary>
    public bool FaltaPreparar => FaltaOMotor || ModeloFaltando.Count > 0;
    public bool FaltaOMotor => Motor.Projeto != "" && !File.Exists(Preencher(Motor.Programa));

    /// <summary>O leitor de fotos, opcional. Só o nosso motor é aberto com ele.</summary>
    public string LeitorDeFotos => Path.Combine(PastaDoModelo, "inkling-2-mini-vision.safetensors");
    public bool LeFotos => Motor.Projeto == ProjetoDoMotor && File.Exists(LeitorDeFotos);

    /// <summary>O modelo auxiliar, opcional: adianta palavras, e o modelo só confere. As respostas não mudam.</summary>
    public string ModeloAuxiliar => Path.Combine(PastaDoModelo, NomeDoAuxiliar);
    public const string NomeDoAuxiliar = "neutrino-2-draft-mac-v4.weights", ProjetoDoAuxiliar = "FermionResearch/Neutrino-2-Draft";
    public bool EscolheMemoria => Motor.Projeto == ProjetoDoMotor && Contexto == 0;

    public static Configuracao Ler()
    {
        var config = File.Exists(Arquivo) ? JsonSerializer.Deserialize<Configuracao>(File.ReadAllText(Arquivo).Replace(ProjetoAntigoDoMotor, ProjetoDoMotor), Opcoes)! : new Configuracao();
        if (config.Motores.Count == 0)
            config.Motores.Add(MotorPadrao());
        if (config.Modelo.Arquivos.Count == 0)
            config.Modelo.Arquivos = ["neutrino-2-mac.weights", "tokenizer.json"];
        if (config.Componentes.Count == 0)
            config.Componentes = ComponentesPadrao();
        return config;
    }

    /// <summary>Quem muda uma lista da configuração também usa lock (config), para ela não mudar no meio da gravação.</summary>
    public void Salvar()
    {
        lock (this)
            Gravar(Arquivo, JsonSerializer.Serialize(this, Opcoes));
    }

    /// <summary>Troca os {nomes} dos argumentos pelos valores.</summary>
    public string Preencher(string texto) => texto.Replace("{pasta}", Pasta).Replace("{modelo}", PastaDoModelo).Replace("{porta}", PortaDoMotor.ToString());

    /// <summary>Grava num arquivo ao lado e troca no fim: uma queda no meio não estraga o que havia.</summary>
    public static void Gravar(string arquivo, string texto)
    {
        // Duas gravações ao mesmo tempo usariam o mesmo arquivo ao lado
        lock (VezDeGravar)
        {
            File.WriteAllText(arquivo + ".tmp", texto);
            File.Move(arquivo + ".tmp", arquivo, overwrite: true);
        }
    }

    private static MotorConfigurado MotorPadrao() => new()
    {
        Nome = "RTX 30",
        Programa = Path.Combine("{pasta}", "motor", OperatingSystem.IsWindows() ? "neutrino2.exe" : "neutrino2"),
        Argumentos =
        [
            "--serve", "--no-browser", "--port", "{porta}", "--weights", Path.Combine("{modelo}", "neutrino-2-mac.weights"),
            "--tokenizer", Path.Combine("{modelo}", "tokenizer.json"), "--kv", "{kv}", "--ctx", "{contexto}", "--copy-draft", "--cache-dir", Path.Combine("{pasta}", "leituras"), "--cache-size", "2048",
        ],
        Projeto = ProjetoDoMotor,
        ArquivoWindows = "neutrino2-rtx30-windows.exe",
        ArquivoLinux = "neutrino2-rtx30-linux",
    };

    private static readonly Lock VezDeGravar = new();
    public const string ProjetoDoMotor = "douglasvervloet/rtx30-engine-for-neutrino2";

    // O endereço até a 1.13.1, que ficou gravado na configuração de quem já usava
    private const string ProjetoAntigoDoMotor = "douglasvervloet/neutrino2-rtx30";

    private static List<Componente> ComponentesPadrao() =>
    [
        new() { Nome = "Motor", Origem = "github-versoes", Projeto = ProjetoDoMotor },
        new() { Nome = "Modelo", Origem = "huggingface", Projeto = "FermionResearch/Neutrino-2", Arquivo = "neutrino-2-mac.weights", Instalada = "08112f22b4d24b6e71f2ea0b5f7dc01f086deab90045c36d524f78ea3a92e1e2" },
    ];
}
