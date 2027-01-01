using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace NeutrinoDesktop;

/// <summary>
/// Olha as telas de um programa aberto, como uma pessoa olharia: entra em cada uma pelos botões da primeira janela e diz o que não aparece.
/// Vale para Windows Forms e outros que usam os controles do Windows; nos demais não acha controles e não diz nada.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class TelasDoPrograma(Process programa)
{
    private const int Folga = 3, MaximoDeBotoes = 12, MaximoDeFotos = 4, MaiorLado = 4000;
    private const uint Clicar = 0xF5, Fechar = 0x10, SemTamanhoOrdemNemFoco = 0x15;
    private const long ComRolagem = 0x300000;
    private static readonly TimeSpan EsperaDaPrimeira = TimeSpan.FromSeconds(8), EsperaDaTela = TimeSpan.FromMilliseconds(1500);

    // Botões que a conferência não aperta: os que fecham e os que fazem algo sem volta ou fora do programa
    private static readonly string[] NaoApertar =
        ["sair", "fechar", "cancelar", "remover", "eliminar", "excluir", "apagar", "limpar", "enviar", "imprimir", "pagar", "comprar", "publicar",
         "exit", "quit", "close", "cancel", "remove", "delete", "clear", "send", "print", "pay", "buy", "publish"];

    private readonly List<string> _problemas = [], _fotos = [];

    /// <summary>O último botão apertado: se o programa cair, foi nele.</summary>
    public string Apertado { get; private set; } = "";

    public string Problemas => string.Join("\n", _problemas.Distinct());

    /// <summary>As telas, para o modelo ver o que a medida não pega (um título sem sentido, por exemplo).</summary>
    public IReadOnlyList<string> Fotos => _fotos;

    public async Task OlharAsync(CancellationToken cancelado)
    {
        var principal = await EsperarAsync([], EsperaDaPrimeira, cancelado);
        if (principal == 0)
            return;
        await Task.Delay(500, cancelado);       // os controles são criados logo depois da janela
        Olhar(principal);
        foreach (var botao in Filhos(principal).Where(EhBotaoDeAbrir).Take(MaximoDeBotoes).ToList())
        {
            if (programa.HasExited)
                return;
            var antes = Janelas();
            Apertado = Texto(botao);
            PostMessage(botao, Clicar, 0, 0);
            var nova = await EsperarAsync(antes, EsperaDaTela, cancelado);
            if (nova == 0)
                continue;
            await Task.Delay(300, cancelado);
            Olhar(nova);
            PostMessage(nova, Fechar, 0, 0);
            await Task.Delay(300, cancelado);
            if (Janelas().Except(antes).Any())
                return;     // perguntou alguma coisa antes de fechar: não responder pela pessoa
        }
        Apertado = "";
    }

    private async Task<nint> EsperarAsync(List<nint> antes, TimeSpan prazo, CancellationToken cancelado)
    {
        for (var tempo = Stopwatch.StartNew(); tempo.Elapsed < prazo && !programa.HasExited; await Task.Delay(100, cancelado))
            if (Janelas().Except(antes).FirstOrDefault() is var janela and not 0)
                return janela;
        return 0;
    }

    private void Olhar(nint janela)
    {
        // Mede na mesma escala do programa, que pode ser outra num monitor com zoom
        nint escala = SetThreadDpiAwarenessContext(GetWindowDpiAwarenessContext(janela));
        try
        {
            Medir(janela);
            if (_fotos.Count < MaximoDeFotos && Fotografar(janela) is { } foto)
                _fotos.Add(foto);
        }
        finally
        {
            SetThreadDpiAwarenessContext(escala);
        }
    }

    // A parte de dentro da janela, mesmo coberta ou fora da vista
    private static string? Fotografar(nint janela)
    {
        const int SoDentroEInteira = 3;
        GetClientRect(janela, out var area);
        if (area.Direita is <= 0 or > MaiorLado || area.Baixo is <= 0 or > MaiorLado)
            return null;
        // Altura negativa: as linhas vêm de cima para baixo
        var formato = new Formato { Tamanho = Marshal.SizeOf<Formato>(), Largura = area.Direita, Altura = -area.Baixo, Planos = 1, Bits = 32 };
        nint tela = CreateCompatibleDC(0), pontos = CreateDIBSection(tela, ref formato, 0, out nint dados, 0, 0), antes = SelectObject(tela, pontos);
        try
        {
            if (pontos == 0 || !PrintWindow(janela, tela, SoDentroEInteira))
                return null;
            using var foto = new Bitmap(PixelFormat.Bgra8888, AlphaFormat.Opaque, dados, new PixelSize(area.Direita, area.Baixo), new Vector(96, 96), area.Direita * 4);
            using var png = new MemoryStream();
            foto.Save(png, PngBitmapEncoderOptions.Default);
            return "data:image/png;base64," + Convert.ToBase64String(png.ToArray());
        }
        finally
        {
            SelectObject(tela, antes);
            DeleteObject(pontos);
            DeleteDC(tela);
        }
    }

    private void Medir(nint janela)
    {
        SetWindowPos(janela, 0, -20000, 0, 0, 0, SemTamanhoOrdemNemFoco);      // fora da vista, para não atrapalhar quem usa o PC
        string tela = $"Tela \"{Texto(janela)}\"";
        var filhos = Filhos(janela);
        // A janela de erro que o Windows Forms mostra quando o clique quebra
        string escrito = string.Join(' ', filhos.Select(Texto).Where(t => t != ""));
        if (escrito.Contains("exception", StringComparison.OrdinalIgnoreCase) || escrito.Contains("exceção", StringComparison.OrdinalIgnoreCase))
        {
            _problemas.Add($"Ao apertar \"{Apertado}\" apareceu um erro: {escrito[..Math.Min(escrito.Length, 1500)]}");
            return;
        }
        foreach (var grupo in filhos.GroupBy(GetParent))
        {
            if ((GetWindowLong(grupo.Key, -16) & ComRolagem) != 0)
                continue;       // com barra de rolagem, o que está fora se alcança
            GetWindowRect(grupo.Key, out var dono);
            List<string> fora = [], cortados = [];
            foreach (var filho in grupo)
            {
                GetWindowRect(filho, out var r);
                int largura = r.Direita - r.Esquerda, altura = r.Baixo - r.Cima;
                if (largura <= 0 || altura <= 0 || Tipo(filho) is not { } tipo)
                    continue;
                int vistaX = Math.Min(r.Direita, dono.Direita) - Math.Max(r.Esquerda, dono.Esquerda), vistaY = Math.Min(r.Baixo, dono.Baixo) - Math.Max(r.Cima, dono.Cima);
                string nome = Texto(filho) is { Length: > 0 and < 60 } texto && tipo != "campo" ? $"{tipo} \"{texto}\"" : tipo;
                if (vistaX <= Folga || vistaY <= Folga)
                    fora.Add(nome);
                else if (tipo != "texto" && (vistaX < largura * .8 || vistaY < altura * .8))
                    cortados.Add(nome);
            }
            string onde = grupo.Key == janela ? tela : $"{tela}, dentro do quadro \"{Texto(grupo.Key)}\" ({dono.Direita - dono.Esquerda}x{dono.Baixo - dono.Cima})";
            string dica = grupo.Key == janela ? "" : " A posição (Location) de um controle conta do canto do quadro onde ele está, não da janela.";
            if (fora.Count > 0)
                _problemas.Add($"{onde}: não aparece, porque ficou fora da área: {Juntar(fora)}.{dica}");
            if (cortados.Count > 0)
                _problemas.Add($"{onde}: aparece cortado: {Juntar(cortados)}.{dica}");
        }
    }

    private static string Juntar(List<string> nomes) => string.Join(", ", nomes.GroupBy(n => n).Select(g => g.Count() == 1 ? g.Key : $"{g.Key} ({g.Count()} vezes)"));

    private static string? Tipo(nint controle)
    {
        string classe = Classe(controle);
        bool tem(string parte) => classe.Contains(parte, StringComparison.OrdinalIgnoreCase);
        return tem("SCROLLBAR") ? null : tem("BUTTON") ? "botão" : tem("COMBOBOX") ? "lista de opções" : tem("EDIT") ? "campo" : tem("LISTBOX") || tem("LISTVIEW") ? "lista" : tem("STATIC") ? "texto" : "quadro";
    }

    private static bool EhBotaoDeAbrir(nint controle)
    {
        string texto = Texto(controle).Replace("&", "");
        // Nos botões do Windows, os quatro últimos bits dizem se é de apertar (0, 1 e 11) ou de marcar
        return Tipo(controle) == "botão" && (GetWindowLong(controle, -16) & 0xF) is 0 or 1 or 11 && texto != ""
            && !NaoApertar.Any(n => texto.Contains(n, StringComparison.OrdinalIgnoreCase));
    }

    private List<nint> Janelas()
    {
        List<nint> achadas = [];
        EnumWindows((janela, _) =>
        {
            GetWindowThreadProcessId(janela, out uint id);
            if (id == programa.Id && IsWindowVisible(janela) && Texto(janela) != "")
                achadas.Add(janela);
            return true;
        }, 0);
        return achadas;
    }

    // Só o que o programa quis mostrar: a aba que não está na frente, por exemplo, fica escondida de propósito
    private static List<nint> Filhos(nint janela)
    {
        List<nint> achados = [];
        EnumChildWindows(janela, (filho, _) =>
        {
            if (IsWindowVisible(filho))
                achados.Add(filho);
            return true;
        }, 0);
        return achados;
    }

    private static string Texto(nint janela)
    {
        var texto = new StringBuilder(2000);
        return GetWindowText(janela, texto, texto.Capacity) > 0 ? texto.ToString().Trim() : "";
    }

    private static string Classe(nint janela)
    {
        var nome = new StringBuilder(256);
        return GetClassName(janela, nome, nome.Capacity) > 0 ? nome.ToString() : "";
    }

    private delegate bool ParaCada(nint janela, nint dado);

    private struct Area { public int Esquerda, Cima, Direita, Baixo; }

    // O BITMAPINFOHEADER do Windows
    private struct Formato { public int Tamanho, Largura, Altura; public short Planos, Bits; public int Compressao, Bytes, PorMetroX, PorMetroY, Cores, Importantes; }

    [DllImport("user32.dll")] private static extern bool GetClientRect(nint janela, out Area area);
    [DllImport("user32.dll")] private static extern bool PrintWindow(nint janela, nint tela, uint como);
    [DllImport("user32.dll")] private static extern nint GetWindowDpiAwarenessContext(nint janela);
    [DllImport("user32.dll")] private static extern nint SetThreadDpiAwarenessContext(nint escala);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint tela);
    [DllImport("gdi32.dll")] private static extern nint CreateDIBSection(nint tela, ref Formato formato, uint uso, out nint dados, nint arquivo, uint inicio);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint tela, nint objeto);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint objeto);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint tela);

    [DllImport("user32.dll")] private static extern bool EnumWindows(ParaCada fazer, nint dado);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(nint janela, ParaCada fazer, nint dado);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint janela, out uint programa);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint janela);
    [DllImport("user32.dll")] private static extern nint GetParent(nint janela);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint janela, out Area area);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint janela, int qual);
    [DllImport("user32.dll", EntryPoint = "PostMessageW")] private static extern bool PostMessage(nint janela, uint mensagem, nint w, nint l);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint janela, nint depois, int x, int y, int largura, int altura, uint como);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint janela, StringBuilder texto, int maximo);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint janela, StringBuilder texto, int maximo);
}
