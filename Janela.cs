using System.Diagnostics;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;

namespace DevJR;

/// <summary>A janela: só a tela, num navegador embutido. Fechar a janela desliga o modelo.</summary>
public sealed class Janela : Window
{
    private sealed record Posicao(int X, int Y, double Largura, double Altura, bool Maximizada);

    private static string ArquivoDaPosicao => Path.Combine(Configuracao.Pasta, "janela.json");
    private bool _podeFechar;
    private readonly Notificacao _notificacao;

    public Janela()
    {
        Title = $"DevJR {typeof(Janela).Assembly.GetName().Version!.ToString(3)}";
        Width = 1200;
        Height = 760;
        MinWidth = 420;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        using (var icone = typeof(Janela).Assembly.GetManifestResourceStream("devjr.ico")!)
            Icon = new WindowIcon(icone);
        UsarTema(ActualThemeVariant == ThemeVariant.Light ? "claro" : "escuro");
        LerPosicao();
        _notificacao = new Notificacao(this, Mostrar);
        if (Programa.Falha is { } falha)
        {
            Content = new TextBlock { Text = falha, TextWrapping = TextWrapping.Wrap, Margin = new(40), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            _podeFechar = true;
            return;
        }
        Content = CriarNavegador();
        Programa.Servidor.MostrarPedido += () => Dispatcher.UIThread.Post(Mostrar);
        Programa.Servidor.FecharPedido += () => Dispatcher.UIThread.Post(Close);
        Programa.Servidor.EscolherPasta = () => Dispatcher.UIThread.InvokeAsync(EscolherPastaAsync);
        Programa.Servidor.SalvarTexto = (nome, texto) => Dispatcher.UIThread.InvokeAsync(() => SalvarTextoAsync(nome, texto));
    }

    private async Task<string?> EscolherPastaAsync()
    {
        var pastas = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = Programa.Config.NoIdioma("Pasta do projeto", "Project folder", "Carpeta del proyecto") });
        return pastas.Count == 0 ? null : pastas[0].TryGetLocalPath();
    }

    private async Task SalvarTextoAsync(string nome, string texto)
    {
        foreach (char invalido in Path.GetInvalidFileNameChars())
            nome = nome.Replace(invalido, ' ');
        var arquivo = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = Programa.Config.NoIdioma("Exportar a conversa", "Export the chat", "Exportar el chat"), SuggestedFileName = nome, DefaultExtension = "md" });
        if (arquivo?.TryGetLocalPath() is { } caminho)
            await File.WriteAllTextAsync(caminho, texto);
    }

    private NativeWebView CriarNavegador()
    {
        string dados = Path.Combine(Configuracao.Pasta, "navegador");
        var inicio = new Uri($"http://127.0.0.1:{Programa.Config.Porta}/");
        var navegador = new NativeWebView { Background = Background };
        navegador.EnvironmentRequested += (_, e) =>
        {
            if (e is WindowsWebView2EnvironmentRequestedEventArgs windows)
                windows.UserDataFolder = dados;
            else if (e is GtkWebViewEnvironmentRequestedEventArgs gtk)
                (gtk.BaseDataDirectory, gtk.BaseCacheDirectory) = (dados, dados);
            else if (e is LinuxWpeWebViewEnvironmentRequestedEventArgs wpe)
                (wpe.DataDirectory, wpe.CacheDirectory) = (dados, dados);
        };
        // A janela nunca sai da tela do DevJR; os links abrem no navegador da pessoa
        navegador.NavigationStarted += (_, e) => e.Cancel = e.Request is { Scheme: "http" or "https" } destino && destino.Authority != inicio.Authority;
        navegador.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (e.Request is { Scheme: "http" or "https" } link)
                Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true });
        };
        // A página nova volta ao tamanho de fábrica
        navegador.NavigationCompleted += (_, _) => ZoomDaTela.Aplicar(navegador, Programa.Config.Tamanho);
        Programa.Servidor.MudarTamanho = tamanho => Dispatcher.UIThread.Post(() => ZoomDaTela.Aplicar(navegador, tamanho));
        navegador.WebMessageReceived += (_, e) => Receber(e.Body ?? "");
        navegador.Source = inicio;
        return navegador;
    }

    /// <summary>A tela avisa o tema escolhido ou, com "pronta:", que uma resposta terminou.</summary>
    private void Receber(string mensagem)
    {
        if (!mensagem.StartsWith("pronta:"))
            UsarTema(mensagem);
        else if (!IsActive)
            _notificacao.Mostrar(mensagem["pronta:".Length..]);
    }

    /// <summary>A barra de título acompanha o tema da tela.</summary>
    private void UsarTema(string nome)
    {
        bool claro = nome == "claro";
        RequestedThemeVariant = claro ? ThemeVariant.Light : ThemeVariant.Dark;
        Background = new SolidColorBrush(Color.Parse(claro ? "#faf9f5" : "#262624"));
    }

    private void Mostrar()
    {
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_podeFechar)
            return;
        e.Cancel = true;
        GuardarPosicao();
        _notificacao.Tirar();
        Hide();   // o motor leva alguns segundos para gravar o que leu
        await Task.Run(async () =>
        {
            await Programa.Motor.DesligarAsync();
            await Programa.Servidor.FecharAsync();
        });
        _podeFechar = true;
        Close();
    }

    private void GuardarPosicao()
    {
        bool maximizada = WindowState == WindowState.Maximized;
        if (WindowState == WindowState.Minimized)
            return;
        var posicao = new Posicao(Position.X, Position.Y, maximizada ? 1200 : Width, maximizada ? 760 : Height, maximizada);
        Configuracao.Gravar(ArquivoDaPosicao, JsonSerializer.Serialize(posicao));
    }

    private void LerPosicao()
    {
        try
        {
            if (!File.Exists(ArquivoDaPosicao) || JsonSerializer.Deserialize<Posicao>(File.ReadAllText(ArquivoDaPosicao)) is not { } posicao)
                return;
            (Width, Height) = (posicao.Largura, posicao.Altura);
            // Só volta para onde estava se ainda houver tela ali (um monitor a menos deixaria a janela fora de vista)
            var canto = new PixelPoint(posicao.X + 60, posicao.Y + 20);
            if (Screens.All.Any(t => t.WorkingArea.Contains(canto)))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Position = new PixelPoint(posicao.X, posicao.Y);
            }
            if (posicao.Maximizada)
                WindowState = WindowState.Maximized;
        }
        catch (JsonException)
        {
            // arquivo estragado: abre no tamanho padrão
        }
    }
}
