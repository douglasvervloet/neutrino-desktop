using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace NeutrinoDesktop;

public static class Programa
{
    public static Configuracao Config { get; private set; } = null!;
    public static Motor Motor { get; private set; } = null!;
    public static Servidor Servidor { get; private set; } = null!;
    public static string? Falha { get; private set; }

    [STAThread]
    public static int Main(string[] argumentos)
    {
        try
        {
            Config = Configuracao.Ler();
            Motor = new Motor(Config);
            Servidor = new Servidor(Config, Motor, new Atualizacoes(Config));
            Task.Run(Servidor.AbrirAsync).GetAwaiter().GetResult();
        }
        catch (IOException) when (Config is not null)
        {
            if (JaEstaAberto())
                return 0;
            Falha = $"A porta {Config.Porta} está em uso por outro programa.";
        }
        catch (System.Text.Json.JsonException e)
        {
            Falha = $"O neutrino.json tem um erro: {e.Message}";
        }
        return AppBuilder.Configure<Aplicativo>().UsePlatformDetect().StartWithClassicDesktopLifetime(argumentos);
    }

    /// <summary>O programa já está aberto: pede que ele mostre a janela.</summary>
    private static bool JaEstaAberto()
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            using var pedido = new HttpRequestMessage(HttpMethod.Post, $"http://127.0.0.1:{Config.Porta}/api/mostrar");
            return http.Send(pedido).IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }
}

public sealed class Aplicativo : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime area)
            area.MainWindow = new Janela();
        base.OnFrameworkInitializationCompleted();
    }
}
