using System.Diagnostics;
using System.Text.RegularExpressions;

namespace DevJR;

/// <summary>
/// Roda o programa de um projeto (console, teste, telas ou servidor) sem deixar que ele estrague nada: só grava na cópia do teste e numa pasta pessoal vazia ao lado dela.
/// Ele ainda lê o computador e usa a rede, de que precisa para achar o .NET, o Python ou o Node e para atender. Os scripts têm um isolamento maior: <see cref="ScriptIsolado"/>.
/// </summary>
public static partial class ProgramaProtegido
{
    public const string Falta = "os programas não são abertos aqui, porque falta o bubblewrap, que protege os arquivos da pessoa: diga a ela para instalá-lo. Confira o código com conferir e termine";
    private const string Aviso = "(No teste, o programa só grava na pasta dele; o resto do computador é só para leitura, e as pastas da pessoa, como AppData e Documentos, também. Se a recusa vier daí, não é defeito: diga à pessoa que essa parte não foi provada)";
    private static readonly Lock Vez = new();
    private static readonly Dictionary<string, string> DeVerdade = [];

    [GeneratedRegex(@"java\.home = (?<pasta>.+)")]
    private static partial Regex CasaDoJava();

    // Por /run se fala com os serviços do computador, com o Docker e, no WSL, com o próprio Windows; por /tmp, com a tela. Fica só o que acha os endereços da rede
    private static readonly string[] SemServicos = ["--size", "16777216", "--tmpfs", "/run", "--ro-bind-try", "/run/systemd/resolve", "/run/systemd/resolve", "--size", "268435456", "--tmpfs", "/tmp", "--unsetenv", "WSL_INTEROP", "--unsetenv", "DISPLAY", "--unsetenv", "WAYLAND_DISPLAY", "--unsetenv", "DBUS_SESSION_BUS_ADDRESS", "--unsetenv", "SSH_AUTH_SOCK"];

    /// <summary>A variável do ambiente parece guardar uma chave ou uma senha? O programa testado não a recebe.</summary>
    internal static bool Segredo(string nome, string? valor) => ((string[])["TOKEN", "SECRET", "PASS", "SENHA", "KEY", "CREDENTIAL"]).Any(s => nome.Contains(s, StringComparison.OrdinalIgnoreCase)) || nome.EndsWith("_PROXY", StringComparison.OrdinalIgnoreCase) && valor?.Contains('@') == true;

    /// <summary>No Linux, depende do bubblewrap.</summary>
    public static bool Pronto => OperatingSystem.IsWindows() || ScriptIsolado.ComBubblewrap();

    // O que aparece quando o programa tenta gravar fora da pasta dele
    [GeneratedRegex(@"UnauthorizedAccess|acesso negado|acesso .{0,300}negado|access (is |to .{1,300} is )denied|permission denied|PermissionError|AccessDeniedException|\bEACCES\b|\bEPERM\b|\bEROFS\b|read-only file system|attempt to write a readonly database|SQLite Error (8|14)\b|unable to open database file", RegexOptions.IgnoreCase)]
    public static partial Regex Barrado();

    /// <summary>O texto, com a explicação de quem recusou quando foi a proteção.</summary>
    public static string Explicar(string texto) => Barrado().IsMatch(texto) ? $"{texto}\n{Aviso}" : texto;

    /// <summary>Muda o pedido de abertura para o modo protegido. "Area" é a área de trabalho onde as janelas abrem. O devolvido apaga a pasta pessoal do teste.</summary>
    public static IDisposable Levar(ProcessStartInfo inicio, AreaEscondida? area = null)
    {
        string lugar = Path.GetFullPath(inicio.WorkingDirectory), casa = Directory.CreateDirectory(lugar + "-casa").FullName;
        inicio.FileName = OndeEsta(inicio.FileName);
        if (OperatingSystem.IsWindows())
            AreaIsolada.LevarProtegido(inicio, area?.Nome);
        else
        {
            foreach (string nome in inicio.Environment.Where(v => Segredo(v.Key, v.Value)).Select(v => v.Key).ToList())
                inicio.Environment.Remove(nome);
            string[] tudo = [inicio.FileName, .. inicio.ArgumentList];
            inicio.FileName = "bwrap";
            inicio.ArgumentList.Clear();
            foreach (string a in (string[])["--ro-bind", "/", "/", "--dev", "/dev", "--proc", "/proc", .. SemServicos, "--unshare-pid", "--unshare-ipc", "--new-session", "--die-with-parent", "--bind", lugar, lugar, "--bind", casa, casa, "--setenv", "HOME", casa, "--setenv", "TMPDIR", casa, "--chdir", lugar, "--", "prlimit", "--nproc=4096", "--fsize=1073741824", "--core=0", "--", .. tudo])
                inicio.ArgumentList.Add(a);
        }
        return new Casa(casa);
    }

    private sealed class Casa(string pasta) : IDisposable
    {
        public void Dispose() => Projeto.ApagarTeste(pasta);
    }

    private static string OndeEsta(string programa)
    {
        if (!OperatingSystem.IsWindows() || Path.IsPathRooted(programa))
            return programa;
        if (programa is not ("python" or "java"))
            return Linguagens.Onde(AppContext.BaseDirectory, programa) ?? programa;
        lock (Vez)
            return DeVerdade.TryGetValue(programa, out string? onde) ? onde : DeVerdade[programa] = Perguntar(programa);
    }

    // O "python" da loja da Microsoft e o "java" da Oracle são atalhos, que o modo protegido não abre: pergunta a eles onde está o de verdade
    private static string Perguntar(string programa)
    {
        string[] pergunta = programa == "python" ? ["-I", "-c", "import sys; print(sys.executable)"] : ["-XshowSettings:properties", "-version"];
        var inicio = new ProcessStartInfo(programa, pergunta) { WorkingDirectory = AppContext.BaseDirectory, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        using var processo = Process.Start(inicio)!;
        processo.StandardInput.Close();
        Task<string> saida = processo.StandardOutput.ReadToEndAsync(), erro = processo.StandardError.ReadToEndAsync();
        string onde = programa == "python" ? saida.Result.Trim() : Path.Combine(CasaDoJava().Match(erro.Result).Groups["pasta"].Value.Trim(), "bin", "java.exe");
        return File.Exists(onde) ? onde : programa;
    }
}
