using System.Text.Encodings.Web;
using System.Text.Json;

namespace NeutrinoDesktop;

/// <summary>Um motor que o aplicativo sabe abrir. Nos argumentos e no ambiente valem {pasta}, {porta} e {contexto}.</summary>
public sealed class MotorConfigurado
{
    public string Nome { get; set; } = "";
    public string Programa { get; set; } = "";
    public List<string> Argumentos { get; set; } = [];
    public Dictionary<string, string> Ambiente { get; set; } = [];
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
    private static readonly JsonSerializerOptions Opcoes = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>O nome na saudação; vazio, a saudação fica sem nome.</summary>
    public string Pessoa { get; set; } = "";
    public int Porta { get; set; } = 8100;
    public int PortaDoMotor { get; set; } = 8098;
    public int Contexto { get; set; } = 32768;
    public int PlacaLivreMb { get; set; } = 1000;
    public string MotorEscolhido { get; set; } = "";
    public List<MotorConfigurado> Motores { get; set; } = [];
    public List<Componente> Componentes { get; set; } = [];

    /// <summary>A pasta dos dados: a do executável ou, no Linux, a do AppImage (por dentro ele é só leitura).</summary>
    public static string Pasta { get; } = Environment.GetEnvironmentVariable("NEUTRINO_PASTA")
        ?? Path.GetDirectoryName(Environment.GetEnvironmentVariable("APPIMAGE"))
        ?? AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    private static string Arquivo => Path.Combine(Pasta, "neutrino.json");

    public MotorConfigurado Motor => Motores.Find(m => m.Nome == MotorEscolhido) ?? Motores[0];

    public static Configuracao Ler()
    {
        var config = File.Exists(Arquivo) ? JsonSerializer.Deserialize<Configuracao>(File.ReadAllText(Arquivo), Opcoes)! : new Configuracao();
        if (config.Motores.Count == 0)
            config.Motores.Add(MotorPadrao());
        return config;
    }

    public void Salvar() => Gravar(Arquivo, JsonSerializer.Serialize(this, Opcoes));

    /// <summary>Troca os {nomes} dos argumentos pelos valores.</summary>
    public string Preencher(string texto) => texto.Replace("{pasta}", Pasta).Replace("{porta}", PortaDoMotor.ToString()).Replace("{contexto}", Contexto.ToString());

    /// <summary>Grava num arquivo ao lado e troca no fim: uma queda no meio não estraga o que havia.</summary>
    public static void Gravar(string arquivo, string texto)
    {
        File.WriteAllText(arquivo + ".tmp", texto);
        File.Move(arquivo + ".tmp", arquivo, overwrite: true);
    }

    private static MotorConfigurado MotorPadrao() => new()
    {
        Nome = "RTX 30",
        Programa = Path.Combine("{pasta}", "motor", OperatingSystem.IsWindows() ? "neutrino2.exe" : "neutrino2"),
        Argumentos =
        [
            "--serve", "--no-browser", "--port", "{porta}", "--weights", Path.Combine("{pasta}", "modelo", "neutrino-2-mac.weights"),
            "--kv", "q4", "--ctx", "{contexto}", "--copy-draft", "--cache-dir", Path.Combine("{pasta}", "leituras"), "--cache-size", "2048",
        ],
    };
}
