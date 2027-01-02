using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace JuniorN;

/// <summary>
/// Olha as telas de um programa aberto, como uma pessoa olharia: entra em cada uma pelos botões da primeira janela e diz o que não aparece.
/// Vale para Windows Forms e outros que usam os controles do Windows; nos demais não acha controles e não diz nada.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class TelasDoPrograma(Process programa)
{
    private const int Folga = 3, MaximoDeBotoes = 12, MaximoDeFotos = 4, MaiorLado = 4000;
    private const uint Clicar = 0xF5, Fechar = 0x10;
    private const long ComRolagem = 0x300000;
    private static readonly TimeSpan EsperaDaPrimeira = TimeSpan.FromSeconds(8), EsperaDaTela = TimeSpan.FromMilliseconds(1500);

    // Botões que a conferência não aperta: os que fecham e os que fazem algo sem volta ou fora do programa
    private static readonly string[] NaoApertar =
        ["sair", "fechar", "cancelar", "remover", "eliminar", "excluir", "apagar", "limpar", "enviar", "imprimir", "pagar", "comprar", "publicar",
         "exit", "quit", "close", "cancel", "remove", "delete", "clear", "send", "print", "pay", "buy", "publish"];

    private readonly List<string> _semRotulo = [], _problemas = [], _fotos = [];
    private readonly List<IReadOnlyList<ControleNaFoto>> _controles = [];
    private readonly Dictionary<string, string> _telas = [];       // botão → o que a tela dele tem escrito

    /// <summary>O último botão apertado: se o programa cair, foi nele.</summary>
    public string Apertado { get; private set; } = "";

    public string Problemas => string.Join("\n", _problemas.Distinct());

    /// <summary>Os campos sem nenhum texto ao lado, em cima ou como título do quadro. O texto de exemplo de dentro do campo não se vê daqui.</summary>
    public string SemRotulo => string.Join("\n", _semRotulo.Distinct());

    /// <summary>As telas, para o modelo ver o que a medida não pega (um título sem sentido, por exemplo).</summary>
    public IReadOnlyList<string> Fotos => _fotos;

    /// <summary>O que há em cada foto: a tela e os controles dela.</summary>
    public IReadOnlyList<IReadOnlyList<ControleNaFoto>> Controles => _controles;

    /// <summary>Chamar de dentro da área escondida onde o programa está.</summary>
    public void Olhar(CancellationToken cancelado)
    {
        var principal = Esperar([], EsperaDaPrimeira, cancelado);
        if (principal == 0)
            return;
        Pausar(500, cancelado);       // os controles são criados logo depois da janela
        Olhar(principal);
        foreach (var botao in Filhos(principal).Where(EhBotaoDeAbrir).Take(MaximoDeBotoes).ToList())
        {
            if (programa.HasExited)
                return;
            var antes = Janelas();
            Apertado = Texto(botao);
            PostMessage(botao, Clicar, 0, 0);
            var nova = Esperar(antes, EsperaDaTela, cancelado);
            if (nova == 0)
                continue;
            Pausar(300, cancelado);
            Olhar(nova);
            _telas[Apertado] = string.Join('|', Filhos(nova).Select(Texto).Prepend(Texto(nova)));
            PostMessage(nova, Fechar, 0, 0);
            Pausar(300, cancelado);
            if (Janelas().Except(antes).Any())
                return;     // perguntou alguma coisa antes de fechar: não responder pela pessoa
        }
        Apertado = "";
        // Só quando todos dão na mesma: dois botões podem abrir a mesma tela de propósito
        if (_telas.Count > 1 && _telas.Values.Distinct().Count() == 1)
            _problemas.Add($"Os botões {string.Join(", ", _telas.Keys.Select(b => $"\"{b}\""))} abrem todos a mesma tela, \"{_telas.Values.First().Split('|')[0]}\". Cada um deve abrir a sua. "
                + "Se os botões são criados num for, a variável do for usada dentro do Click já tem o valor final quando a pessoa clica: copie para outra variável dentro do for.");
    }

    private static void Pausar(int milissegundos, CancellationToken cancelado)
    {
        cancelado.WaitHandle.WaitOne(milissegundos);
        cancelado.ThrowIfCancellationRequested();
    }

    private nint Esperar(List<nint> antes, TimeSpan prazo, CancellationToken cancelado)
    {
        for (var tempo = Stopwatch.StartNew(); tempo.Elapsed < prazo && !programa.HasExited; Pausar(100, cancelado))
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
            {
                _fotos.Add(foto);
                _controles.Add(OndeEstao(janela));
            }
        }
        finally
        {
            SetThreadDpiAwarenessContext(escala);
        }
    }

    // Um campo não tem nome escrito nele: vale o texto logo à esquerda ou acima
    private static List<ControleNaFoto> OndeEstao(nint janela)
    {
        var canto = new Ponto();
        ClientToScreen(janela, ref canto);
        GetClientRect(janela, out var area);
        var vistos = new List<(string Tipo, string Texto, Area Onde)>();
        foreach (nint filho in Filhos(janela))
            if (Tipo(filho) is { } tipo && Tipo(GetParent(filho)) != "lista de opções" && GetWindowRect(filho, out var r))
                vistos.Add((tipo, Texto(filho), r));
        var achados = vistos.Select(v => new ControleNaFoto(Nome(v), v.Onde.Esquerda - canto.X, v.Onde.Cima - canto.Y, v.Onde.Direita - v.Onde.Esquerda, v.Onde.Baixo - v.Onde.Cima));
        return [new($"tela \"{Texto(janela)}\"", 0, 0, area.Direita, area.Baixo), .. achados];

        string Nome((string Tipo, string Texto, Area Onde) v)
        {
            if (v.Tipo is "botão" or "texto" or "quadro")
                return v.Texto == "" ? v.Tipo : $"{v.Tipo} \"{v.Texto}\"";
            var perto = vistos.Where(t => t.Tipo == "texto" && t.Texto != "" && t.Onde.Esquerda <= v.Onde.Direita && t.Onde.Cima < v.Onde.Baixo && (t.Onde.Direita <= v.Onde.Esquerda + Folga || t.Onde.Baixo <= v.Onde.Cima + Folga))
                .OrderBy(t => t.Onde.Baixo <= v.Onde.Cima + Folga).ThenBy(t => Math.Max(0, v.Onde.Esquerda - t.Onde.Direita) + Math.Max(0, v.Onde.Cima - t.Onde.Baixo)).FirstOrDefault();
            return perto.Texto is null ? v.Tipo : $"{v.Tipo} de \"{perto.Texto.TrimEnd(':', ' ')}\"";
        }
    }

    // A parte de dentro da janela, mesmo coberta ou na área escondida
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

    private void MedirRotulos(string tela, IReadOnlyList<nint> filhos)
    {
        const int Longe = 260, Acima = 34;
        List<(nint Janela, string Tipo, Area Onde)> todos = [];
        foreach (nint filho in filhos)
            if (Tipo(filho) is { } tipo && GetWindowRect(filho, out var r) && r.Direita > r.Esquerda && r.Baixo > r.Cima)
                todos.Add((filho, tipo, r));
        bool DePreencher((nint Janela, string Tipo, Area Onde) t) => t.Tipo is "campo" or "lista" or "lista de opções" && Tipo(GetParent(t.Janela)) != "lista de opções";
        var campos = todos.Where(DePreencher).ToList();
        // Cada texto é de um campo só: o primeiro à direita, na mesma linha; se não há, o primeiro embaixo. O rótulo do vizinho não serve
        HashSet<nint> comTexto = [];
        foreach (var t in todos.Where(t => t.Tipo == "texto" && Texto(t.Janela).Trim() != ""))
        {
            var lado = campos.Where(c => c.Onde.Esquerda >= t.Onde.Esquerda && c.Onde.Cima < t.Onde.Baixo && c.Onde.Baixo > t.Onde.Cima && c.Onde.Esquerda - t.Onde.Direita < Longe).OrderBy(c => c.Onde.Esquerda).FirstOrDefault();
            var baixo = campos.Where(c => c.Onde.Cima >= t.Onde.Baixo - Folga && c.Onde.Cima - t.Onde.Baixo < Acima && c.Onde.Esquerda < t.Onde.Direita && c.Onde.Direita > t.Onde.Esquerda).OrderBy(c => c.Onde.Cima).ThenBy(c => Math.Abs(c.Onde.Esquerda - t.Onde.Esquerda)).FirstOrDefault();
            comTexto.Add(lado.Janela != 0 ? lado.Janela : baixo.Janela);
        }
        foreach (var campo in campos.Where(c => c.Tipo != "lista"))
        {
            var c = campo.Onde;
            bool temTexto = comTexto.Contains(campo.Janela);
            // Um campo sozinho num quadro com título: o título diz o que é
            nint quadro = GetParent(campo.Janela);
            bool noQuadro = Tipo(quadro) == "quadro" && Texto(quadro) != "" && campos.Count(t => GetParent(t.Janela) == quadro) == 1;
            if (!temTexto && !noQuadro)
                _semRotulo.Add($"{tela}: {campo.Tipo} de {c.Direita - c.Esquerda}x{c.Baixo - c.Cima}{(Texto(campo.Janela) is { Length: > 0 and < 40 } escrito ? $", com \"{escrito}\"" : "")}");
        }
    }

    private void Medir(nint janela)
    {
        string tela = $"Tela \"{Texto(janela)}\"";
        var filhos = Filhos(janela);
        // A janela de erro que o Windows Forms mostra quando o clique quebra
        string escrito = string.Join(' ', filhos.Select(Texto).Where(t => t != ""));
        if (escrito.Contains("exception", StringComparison.OrdinalIgnoreCase) || escrito.Contains("exceção", StringComparison.OrdinalIgnoreCase))
        {
            _problemas.Add($"Ao apertar \"{Apertado}\" apareceu um erro: {escrito[..Math.Min(escrito.Length, 1500)]}");
            return;
        }
        MedirRotulos(tela, filhos);
        foreach (var grupo in filhos.GroupBy(GetParent))
        {
            if ((GetWindowLong(grupo.Key, -16) & ComRolagem) != 0)
                continue;       // com barra de rolagem, o que está fora se alcança
            GetWindowRect(grupo.Key, out var dono);
            List<string> fora = [], cortados = [], cobertos = [], atras = [];
            List<Area> porCima = [];        // o Windows lista primeiro o que está na frente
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
                else if (porCima.Any(c => Math.Min(r.Direita, c.Direita) - Math.Max(r.Esquerda, c.Esquerda) >= largura * .8 && Math.Min(r.Baixo, c.Baixo) - Math.Max(r.Cima, c.Cima) >= altura * .8))
                    cobertos.Add(nome);
                else if (tipo is "quadro" or "lista" && porCima.Any(c => TapaUmaBorda(c, r)))
                    atras.Add(nome);
                porCima.Add(r);
            }
            string onde = grupo.Key == janela ? tela : $"{tela}, dentro do quadro \"{Texto(grupo.Key)}\" ({dono.Direita - dono.Esquerda}x{dono.Baixo - dono.Cima})";
            string dica = grupo.Key == janela ? "" : " A posição (Location) de um controle conta do canto do quadro onde ele está, não da janela.";
            if (fora.Count > 0)
                _problemas.Add($"{onde}: não aparece, porque ficou fora da área: {Juntar(fora)}.{dica}");
            if (cortados.Count > 0)
                _problemas.Add($"{onde}: aparece cortado: {Juntar(cortados)}.{dica}");
            if (cobertos.Count > 0)
                _problemas.Add($"{onde}: existe, mas ninguém vê, porque outro controle está por cima: {Juntar(cobertos)}. O que fica dentro de um quadro deve ser adicionado ao quadro (quadro.Controls.Add), com a posição contada do canto dele, e não à janela.");
            if (atras.Count > 0)
                _problemas.Add($"{onde}: uma parte fica escondida atrás de outro controle: {Juntar(atras)}. Com Dock, o controle de DockStyle.Fill deve ser o primeiro no Controls.Add, antes dos de Top, Left, Right e Bottom.");
        }
    }

    // Uma barra por cima de um lado inteiro: o engano comum de DockStyle.Fill junto com Top, Left ou Bottom
    private static bool TapaUmaBorda(Area cima, Area baixo)
    {
        int x = Math.Min(cima.Direita, baixo.Direita) - Math.Max(cima.Esquerda, baixo.Esquerda), y = Math.Min(cima.Baixo, baixo.Baixo) - Math.Max(cima.Cima, baixo.Cima);
        bool deitada = x >= (baixo.Direita - baixo.Esquerda) * .7 && y > Folga && (cima.Cima <= baixo.Cima || cima.Baixo >= baixo.Baixo);
        bool emPe = y >= (baixo.Baixo - baixo.Cima) * .7 && x > Folga && (cima.Esquerda <= baixo.Esquerda || cima.Direita >= baixo.Direita);
        return deitada || emPe;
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

    // A área escondida é só do programa: toda janela dela é dele
    private static List<nint> Janelas()
    {
        List<nint> achadas = [];
        EnumWindows((janela, _) =>
        {
            if (IsWindowVisible(janela) && Texto(janela) != "")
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

    private struct Ponto { public int X, Y; }
    private struct Area { public int Esquerda, Cima, Direita, Baixo; }

    // O BITMAPINFOHEADER do Windows
    private struct Formato { public int Tamanho, Largura, Altura; public short Planos, Bits; public int Compressao, Bytes, PorMetroX, PorMetroY, Cores, Importantes; }

    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint janela, ref Ponto ponto);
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
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint janela);
    [DllImport("user32.dll")] private static extern nint GetParent(nint janela);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint janela, out Area area);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint janela, int qual);
    [DllImport("user32.dll", EntryPoint = "PostMessageW")] private static extern bool PostMessage(nint janela, uint mensagem, nint w, nint l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint janela, StringBuilder texto, int maximo);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint janela, StringBuilder texto, int maximo);
}
