using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Platform;

namespace NeutrinoDesktop;

/// <summary>O tamanho da tela (letras, ícones e espaços), em %. O componente do navegador não oferece isso: o pedido vai direto ao WebView2 ou ao WebKit.</summary>
public static class ZoomDaTela
{
    public static readonly int[] Tamanhos = [80, 90, 100, 110, 125, 150, 175, 200];

    public static void Aplicar(NativeWebView navegador, int porcento)
    {
        double zoom = porcento / 100.0;
        switch (navegador.TryGetPlatformHandle())
        {
            case IWindowsWebView2PlatformHandle { CoreWebView2Controller: var controle and not 0 }:
                // ICoreWebView2Controller::put_ZoomFactor é a nona função da interface (três do IUnknown, IsVisible, Bounds e ZoomFactor)
                nint funcao = Marshal.ReadIntPtr(Marshal.ReadIntPtr(controle), 8 * nint.Size);
                Marshal.GetDelegateForFunctionPointer<MudarZoom>(funcao)(controle, zoom);
                break;
            case IGtkWebViewPlatformHandle { WebKitWebView: var tela and not 0 }:
                NoWebKit(tela, zoom, "libwebkit2gtk-4.1.so.0", "libwebkit2gtk-4.0.so.37");
                break;
            case ILinuxWpePlatformHandle { WebKitWebView: var tela and not 0 }:
                NoWebKit(tela, zoom, "libWPEWebKit-2.0.so.1", "libWPEWebKit-1.1.so.0", "libWPEWebKit-1.0.so.3");
                break;
        }
    }

    private static void NoWebKit(nint tela, double zoom, params string[] bibliotecas)
    {
        foreach (string nome in bibliotecas)
            // Só a biblioteca que o navegador já abriu serve: outra versão não conhece esta tela
            if (dlopen(nome, 0x1 | 0x4) is not 0 and var biblioteca && NativeLibrary.TryGetExport(biblioteca, "webkit_web_view_set_zoom_level", out nint funcao))
            {
                Marshal.GetDelegateForFunctionPointer<MudarZoomDoWebKit>(funcao)(tela, zoom);
                return;
            }
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int MudarZoom(nint controle, double zoom);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void MudarZoomDoWebKit(nint tela, double zoom);

    [DllImport("libc")] private static extern nint dlopen(string nome, int opcoes);   // RTLD_LAZY e RTLD_NOLOAD
}
