using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace NeutrinoDesktop;

/// <summary>Notificação do sistema. No Windows, o clique nela mostra a janela; no Linux, usa o notify-send.</summary>
public sealed class Notificacao
{
    private const uint Aviso = 0x8000 + 1;   // mensagem que o Windows manda à janela sobre a notificação
    private readonly Window _janela;
    private readonly Action _aoClicar;
    private nint _icone;

    public Notificacao(Window janela, Action aoClicar)
    {
        _janela = janela;
        _aoClicar = aoClicar;
        if (OperatingSystem.IsWindows())
            Win32Properties.AddWndProcHookCallback(janela, Receber);
    }

    public void Mostrar(string texto)
    {
        if (OperatingSystem.IsWindows())
        {
            if (_icone == 0)
                ExtractIconExW(Environment.ProcessPath!, 0, out _icone, 0, 1);
            Tirar();
            var dados = Dados();
            dados.Opcoes = 0x1 | 0x2 | 0x10;   // NIF_MESSAGE, NIF_ICON e NIF_INFO
            dados.Mensagem = Aviso;
            dados.Icone = dados.IconeGrande = _icone;
            dados.Titulo = "Neutrino";
            dados.Texto = texto.Length > 200 ? texto[..200] + "…" : texto;
            dados.OpcoesDoTexto = 0x4 | 0x20;   // o ícone do programa, grande
            Shell_NotifyIconW(0, ref dados);
            return;
        }
        try
        {
            Process.Start("notify-send", ["--app-name=Neutrino", "--", "Neutrino", texto])?.Dispose();
        }
        catch (Win32Exception)
        {
            // o sistema não tem o notify-send: fica sem notificação
        }
    }

    /// <summary>Tira o ícone que a notificação deixa ao lado do relógio.</summary>
    public void Tirar()
    {
        if (!OperatingSystem.IsWindows())
            return;
        var dados = Dados();
        Shell_NotifyIconW(2, ref dados);
    }

    private nint Receber(nint janela, uint mensagem, nint w, nint l, ref bool tratada)
    {
        if (mensagem != Aviso)
            return 0;
        tratada = true;
        const int sumiu = 0x403, venceu = 0x404, clicada = 0x405;
        if (l is sumiu or venceu or clicada)
            Tirar();
        if (l == clicada)
            _aoClicar();
        return 0;
    }

    private DadosDoIcone Dados() => new()
    {
        Tamanho = Marshal.SizeOf<DadosDoIcone>(), Janela = _janela.TryGetPlatformHandle()?.Handle ?? 0, Id = 1, Dica = "", Texto = "", Titulo = "",
    };

    /// <summary>NOTIFYICONDATAW.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DadosDoIcone
    {
        public int Tamanho;
        public nint Janela;
        public uint Id, Opcoes, Mensagem;
        public nint Icone;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Dica;
        public uint Estado, MascaraDoEstado;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Texto;
        public uint Versao;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Titulo;
        public uint OpcoesDoTexto;
        public Guid Item;
        public nint IconeGrande;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIconW(uint acao, ref DadosDoIcone dados);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconExW(string arquivo, int indice, out nint grande, nint pequeno, uint quantos);
}
