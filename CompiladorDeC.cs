namespace DevJR;

/// <summary>O comando que compila C e C++: o gcc, o clang ou, no Windows, o do Visual Studio.</summary>
public static class CompiladorDeC
{
    private static readonly Lazy<string?> DoVisualStudio = new(AcharNoVisualStudio);

    /// <summary>Só confere, sem gerar o programa. Vazio quando não há compilador.</summary>
    public static string Conferir(string pasta, string arquivos, bool soC) => Achar(pasta, soC) is { } qual ? $"{qual} -fsyntax-only -Wall {arquivos}" : DoVisualStudio.Value is { } cl ? $"{cl} /Zs /W3 {arquivos}" : "";

    public static string Montar(string pasta, string arquivos, bool soC, string programa) => Achar(pasta, soC) is { } qual ? $"{qual} -o {programa} {arquivos} -lm" : DoVisualStudio.Value is { } cl ? $"{cl} /Fe:{programa} {arquivos}" : "";

    private static string? Achar(string pasta, bool soC) => (soC ? (string[])["gcc", "clang", "cc"] : ["g++", "clang++", "c++"]).FirstOrDefault(c => Linguagens.Onde(pasta, c) is not null);

    // O cl.exe só funciona depois do arquivo que prepara os caminhos dele
    private static string? AcharNoVisualStudio()
    {
        if (!OperatingSystem.IsWindows())
            return null;
        foreach (var lugar in new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
        {
            string pasta = Path.Combine(Environment.GetFolderPath(lugar), "Microsoft Visual Studio");
            if (!Directory.Exists(pasta))
                continue;
            // Pasta do ano ou da versão, e dentro dela a da edição. Sem as ferramentas de C++, falta o VC\Tools\MSVC
            foreach (string edicao in Directory.GetDirectories(pasta).OrderDescending().SelectMany(Directory.GetDirectories))
                if (Path.Combine(edicao, "VC", "Auxiliary", "Build", "vcvars64.bat") is var preparar && File.Exists(preparar) && Directory.Exists(Path.Combine(edicao, "VC", "Tools", "MSVC")))
                    return $"call \"{preparar}\" >nul && cl /nologo /utf-8 /EHsc /std:c++20 /D_CRT_SECURE_NO_WARNINGS";
        }
        return null;
    }
}
