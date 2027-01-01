using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace NeutrinoDesktop;

/// <summary>Tira o texto de um PDF. As páginas que são só imagem (digitalizadas) não têm texto para tirar.</summary>
public static class LeitorDePdf
{
    /// <summary>O texto das páginas inteiras que cabem em tantas letras; o resto fica de fora, e o texto diz isso.</summary>
    public static ResultadoDaAcao Ler(byte[] dados, int letras)
    {
        try
        {
            using var documento = PdfDocument.Open(dados);
            var texto = new StringBuilder();
            bool temTexto = false;
            int lidas = 0;
            foreach (var pagina in documento.GetPages())
            {
                string daPagina = ContentOrderTextExtractor.GetText(pagina, addDoubleNewline: true).ReplaceLineEndings("\n").Replace("\0", "").Trim();
                if (texto.Length + daPagina.Length + 30 > letras)
                    break;
                temTexto |= daPagina != "";
                texto.Append($"[Página {pagina.Number}]\n{daPagina}\n\n");
                lidas++;
            }
            int total = documento.NumberOfPages;
            if (lidas == 0)
                return new(false, "não cabe na conversa.");
            if (!temTexto)
                return new(false, "o PDF é só imagem, sem texto para ler.");
            return new(true, lidas == total ? texto.ToString().TrimEnd() : $"{texto}(só as páginas 1 a {lidas} de {total}: o resto não coube)");
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return new(false, "o PDF não abriu (pode ter senha ou estar estragado).");   // o leitor lança erros de vários tipos
        }
    }
}
