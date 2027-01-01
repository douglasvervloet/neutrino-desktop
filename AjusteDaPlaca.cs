namespace NeutrinoDesktop;

/// <summary>
/// Quanto o motor usa da placa: tamanho da conversa, precisão da memória dela, memória que precisa estar livre para ligar,
/// se abre com o modelo auxiliar (que adianta palavras e escreve mais rápido) e o limite de memória (0, o que o motor escolher).
/// </summary>
public sealed record AjusteDaPlaca(int Contexto, string Kv, int LivreMb, bool Auxiliar = false, int LimiteMb = 0)
{
    private const int ReservaMb = 249;      // o que o driver guarda e o motor não enxerga

    // Do que usa mais memória ao que usa menos. Os números das placas menores foram medidos numa RTX 3060 de 6 GB
    private static readonly AjusteDaPlaca[] Pequenas = [new(98304, "q4", 5920), new(65536, "q4", 5830, true), new(65536, "q4", 5690), new(32768, "q4", 5600, true), new(32768, "q4", 5200)];
    private static readonly AjusteDaPlaca[] Grandes = [new(131072, "q8", 8600, true), new(131072, "q8", 8400), new(65536, "q8", 7200, true), new(65536, "q8", 7000)];

    /// <summary>O mais simples, que o motor já abria antes de haver escolha.</summary>
    public static AjusteDaPlaca Para(int totalMb) => totalMb >= 9500 ? Grandes[^1] : Pequenas[^1];

    /// <summary>O melhor que cabe na memória livre: a conversa maior ou, com <paramref name="maior"/> falso, o modelo auxiliar antes dela.</summary>
    public static AjusteDaPlaca Escolher(int livreMb, int totalMb, bool temAuxiliar, bool maior)
    {
        var simples = Para(totalMb);
        var cabem = (totalMb >= 9500 ? Grandes : Pequenas).Where(a => a.LivreMb <= livreMb && (temAuxiliar || !a.Auxiliar)).ToList();
        // A conversa maior de todas é só para quem precisa dela: deixa o auxiliar de fora
        var melhor = maior ? cabem.FirstOrDefault() : cabem.Where(a => a.Auxiliar || a.Contexto <= 65536).OrderByDescending(a => a.Auxiliar).FirstOrDefault();
        return melhor is null || melhor == simples ? simples : melhor with { LimiteMb = livreMb - ReservaMb };
    }
}
