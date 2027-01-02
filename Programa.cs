using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace DevJR;

public static class Programa
{
    public static Configuracao Config { get; private set; } = null!;
    public static Motor Motor { get; private set; } = null!;
    public static Servidor Servidor { get; private set; } = null!;
    public static string? Falha { get; private set; }

    [STAThread]
    public static int Main(string[] argumentos)
    {
        if (ModoSilencioso.Atender(argumentos) is { } terminou)
            return terminou;
        if (OperatingSystem.IsWindows() && (AreaEscondida.Abrir(argumentos) ?? AreaIsolada.Abrir(argumentos)) is { } codigo)
            return codigo;
        try
        {
            if (FaltaONavegador())
                Falha = "Falta o WebKitGTK, que mostra a tela. No Ubuntu:\n\nsudo apt install libwebkit2gtk-4.1-0";
            EsperarOAnterior(argumentos);
            Baixador.ApagarOAnterior();
            Config = Configuracao.Ler();
            Motor = new Motor(Config);
            Servidor = new Servidor(Config, Motor, new Atualizacoes(Config), new Baixador(Config, Motor), new Projeto(Config), new Internet());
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

    // Aberto por uma atualização: a porta só fica livre quando o aplicativo antigo fecha
    private static void EsperarOAnterior(string[] argumentos)
    {
        if (argumentos is not ["--depois-de", var id])
            return;
        try
        {
            using var anterior = System.Diagnostics.Process.GetProcessById(int.Parse(id));
            anterior.WaitForExit(TimeSpan.FromSeconds(30));
        }
        catch (ArgumentException)
        {
            // já fechou
        }
    }

    /// <summary>No Windows o WebView2 já vem com o sistema; no Linux o navegador embutido é instalado à parte.</summary>
    private static bool FaltaONavegador()
    {
        string[] bibliotecas = ["libwebkit2gtk-4.1.so.0", "libWPEWebKit-2.0.so.1"];
        return OperatingSystem.IsLinux() && !bibliotecas.Any(b => NativeLibrary.TryLoad(b, out _));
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
    private PosixSignalRegistration? _encerrar;

    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime area)
        {
            area.MainWindow = new Janela();
            // Desligar o computador ou um "kill" fecha como o X da janela: o motor sai junto
            _encerrar = PosixSignalRegistration.Create(PosixSignal.SIGTERM, sinal =>
            {
                sinal.Cancel = true;
                Dispatcher.UIThread.Post(area.MainWindow.Close);
            });
        }
        base.OnFrameworkInitializationCompleted();
    }
}
