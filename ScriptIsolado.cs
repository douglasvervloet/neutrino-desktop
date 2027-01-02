using System.Diagnostics;
using System.Text.RegularExpressions;

namespace DevJR;

/// <summary>
/// Roda um script de PowerShell, bash ou .bat sem risco para o computador: no Windows, no AppContainer (<see cref="AreaIsolada"/>); no Linux e no WSL, pelo bubblewrap.
/// Ele só grava na pasta do caso, não vê os arquivos da pessoa e não usa a rede.
/// </summary>
public static partial class ScriptIsolado
{
    /// <summary>Como a pasta do caso aparece dentro do isolamento.</summary>
    public const string PastaNoPowerShell = @"Teste:\", PastaNoLinux = "/trabalho/";
    private const int SegundosNoLinux = 14, SegundosParaResponder = 20;     // menos que o prazo do caso: ele termina lá dentro antes de a pasta ser apagada
    private static readonly string[] Finais = [".ps1", ".sh", ".bash", ".bat", ".cmd"];
    private static readonly Lock Vez = new();
    private static bool _comBubblewrap;
    private static DateTime _perguntado;

    [GeneratedRegex(@"^(?<nome>-[A-Za-z]\w*)(?<valor>:.+)?$")]
    private static partial Regex NomeDeParametro();

    [GeneratedRegex(@"^\$(true|false|null)$", RegexOptions.IgnoreCase)]
    private static partial Regex ValorPronto();

    [GeneratedRegex("['\u2018\u2019\u201A\u201B]")]
    private static partial Regex Aspas();

    [GeneratedRegex(@"\A#!.*\b(sh|dash)\b")]
    private static partial Regex ParaOSh();

    // O que o isolamento barra de propósito. Com isso na saída, não dá para saber se o erro é do script
    [GeneratedRegex(@"acesso negado|foi negado|acesso ao registro|(access|permission)( to .{1,300})? (is |was )?denied|não é permitido|registry access is not allowed|UnauthorizedAccess|PermissionDenied|ScriptRequiresElevation|0x80070005|proibida pelas permissões|forbidden by its access permissions|Gerenciador de Controle de Serviços|Service Control Manager|recurso CIM|CIM resource|classe não registrada|class not registered|Network is unreachable|Read-only file system|Temporary failure in name resolution|Could not resolve host|No such host is known|host não é conhecido|name could not be resolved|nome remoto não pôde|Name or service not known|Operation not permitted|not been booted with systemd|connect to bus|0x80041003", RegexOptions.IgnoreCase)]
    public static partial Regex Barrado();

    // Erro de quem escreveu o script, e não um aviso que ele dá à pessoa
    [GeneratedRegex(@"FullyQualifiedErrorId\s*:\s*(CommandNotFoundException|NamedParameterNotFound|PositionalParameterNotFound|MissingArgument|AmbiguousParameterSet|Parameter\w*(Transformation|Validation)Error|CannotConvertArgument|VariableIsUndefined|PropertyNotFoundStrict|PropertyAssignmentException|PropertyNotFound|MethodNotFound|MethodCountCouldNotFindBest|InvokeMethodOnNull|NullArray|TypeNotFound|InvalidCast|ConvertToFinalInvalidCast|op_\w+|BadExpression|StrictMode\w+|\w+Exception\s*$)|CategoryInfo\s*:\s*ParserError|: line \d+: .*(command not found|unbound variable|syntax error|bad substitution)|^\S+: \d+: .*(not found|Syntax error|Bad substitution|parameter not set)|sintaxe do comando está incorreta|syntax of the command is incorrect|encontrar o rótulo|cannot find the batch label|não é reconhecido como um comando|is not recognized as an internal|(não é|era) esperad[oa] neste momento|was unexpected at this time", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    public static partial Regex Quebrou();

    /// <summary>Os scripts da pasta que dá para rodar aqui, do mais provável ao menos.</summary>
    public static List<string> Achar(string raiz, IEnumerable<FileInfo> arquivos) => [.. arquivos
        .Where(a => Finais.Contains(a.Extension.ToLowerInvariant()) && DaParaRodar(raiz, a))
        .Select(a => Path.GetRelativePath(raiz, a.FullName))
        .OrderBy(a => a.Contains(Path.DirectorySeparatorChar)).ThenBy(a => a, StringComparer.OrdinalIgnoreCase)];

    /// <summary>No Windows, o .sh roda no Linux do WSL, e o resto no AppContainer.</summary>
    public static bool PeloWsl(ProcessStartInfo inicio) => inicio.FileName == Wsl;

    private static string Wsl => Path.Combine(Environment.SystemDirectory, "wsl.exe");

    private static bool DaParaRodar(string raiz, FileInfo script) => script.Extension.ToLowerInvariant() switch
    {
        ".ps1" => Linguagens.Onde(raiz, PowerShellDe(script.FullName)) is not null && (OperatingSystem.IsWindows() || ComBubblewrap()),
        ".bat" or ".cmd" => OperatingSystem.IsWindows(),
        _ => (!OperatingSystem.IsWindows() || Linguagens.Onde(raiz, "wsl") is not null) && ComBubblewrap(),
    };

    private static string PowerShellDe(string script) => !OperatingSystem.IsWindows() || ScriptsDoProjeto.ParaA7().IsMatch(File.ReadAllText(script)) ? "pwsh" : "powershell";

    /// <summary>"Lugar" é a pasta do caso, a única onde o script grava; a casa dele fica ao lado, para não se misturar.</summary>
    public static ProcessStartInfo Preparar(string lugar, string script, string[] argumentos)
    {
        string caminho = Path.Combine(lugar, script);
        if (Path.GetExtension(script).ToLowerInvariant() is ".sh" or ".bash")
            return NoBubblewrap(lugar, [ParaOSh().IsMatch(File.ReadAllText(caminho)) ? "sh" : "bash", "./" + script.Replace('\\', '/'), .. argumentos]);
        if (script.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase))
        {
            string[] comando = [OndeEsta(PowerShellDe(caminho)), "-NoProfile", .. OperatingSystem.IsWindows() ? ["-ExecutionPolicy", "Bypass"] : Array.Empty<string>(), "-Command", NoPowerShell(script, argumentos)];
            return OperatingSystem.IsWindows() ? new(comando[0], comando[1..]) { WorkingDirectory = lugar } : NoBubblewrap(lugar, comando);
        }
        return new(Path.Combine(Environment.SystemDirectory, "cmd.exe"), ["/d", "/c", "call", @".\" + script, .. argumentos]) { WorkingDirectory = lugar };
    }

    private static string NoPowerShell(string script, string[] argumentos)
    {
        // O PowerShell não fica numa pasta quando não enxerga as de cima: a do caso vira a raiz de uma unidade
        string raiz = OperatingSystem.IsWindows() ? $"$null = New-PSDrive Teste FileSystem ([Environment]::CurrentDirectory) -Scope Global; Set-Location {PastaNoPowerShell}; " : "";
        // Linhas largas e o nome de cada erro, que dizem ao modelo o que houve
        string ajustes = "$env:NO_COLOR = '1'; $ErrorView = 'NormalView'; $ProgressPreference = 'SilentlyContinue'; try { [Console]::OutputEncoding = [Console]::InputEncoding = [Text.UTF8Encoding]::new($false); $Host.UI.RawUI.BufferSize = [Management.Automation.Host.Size]::new(200, 3000) } catch { $Error.Clear() }; ";
        string chamada = $"& {Texto("./" + script.Replace('\\', '/'))} {string.Join(' ', argumentos.Select(Argumento))}";
        // O mesmo código que o -File daria: só o "exit" do script conta, e não o de um programa chamado por ele
        return raiz + ajustes + "$global:LASTEXITCODE = 0; " + chamada + "; if ($?) { exit 0 }; exit [Math]::Max(1, $LASTEXITCODE)";
    }

    private static string Argumento(string valor) => NomeDeParametro().Match(valor) is { Success: true } p
        ? p.Groups["nome"].Value + (p.Groups["valor"] is { Success: true } v ? ":" + Argumento(v.Value[1..]) : "")
        : ValorPronto().IsMatch(valor) ? valor : Texto(valor);

    // O PowerShell aceita também as aspas curvas
    private static string Texto(string valor) => $"'{Aspas().Replace(valor, "$0$0")}'";

    // Fora da pasta do projeto, que pode ter um programa com o mesmo nome
    private static string OndeEsta(string powerShell) => !OperatingSystem.IsWindows() ? powerShell
        : powerShell == "powershell" ? Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe")
        : Linguagens.Onde(AppContext.BaseDirectory, powerShell) ?? powerShell;

    private static ProcessStartInfo NoBubblewrap(string lugar, string[] comando)
    {
        string[] sistema = [.. new[] { "/bin", "/sbin", "/lib", "/lib64", "/opt", "/snap" }.SelectMany(p => new[] { "--ro-bind-try", p, p })];
        var inicio = DoLinux(["timeout", "-k", "1", $"{SegundosNoLinux}", "bwrap", "--unshare-all", "--new-session", "--die-with-parent", "--clearenv",
            "--setenv", "PATH", "/usr/local/bin:/usr/bin:/bin:/usr/sbin:/sbin:/snap/bin", "--setenv", "LANG", "C.UTF-8", "--setenv", "HOME", "/tmp/casa", "--setenv", "USER", "pessoa",
            "--ro-bind", "/usr", "/usr", .. sistema, "--ro-bind", "/etc", "/etc", "--proc", "/proc", "--dev", "/dev", "--size", "268435456", "--tmpfs", "/tmp", "--dir", "/tmp/casa",
            "--bind", ".", PastaNoLinux.TrimEnd('/'), "--chdir", PastaNoLinux.TrimEnd('/'), "--", "prlimit", "--nproc=4096", "--fsize=1073741824", "--core=0", "--", .. comando], lugar);
        inicio.WorkingDirectory = lugar;
        return inicio;
    }

    // No Windows, pelo WSL
    private static ProcessStartInfo DoLinux(string[] comando, string? pasta = null) =>
        OperatingSystem.IsWindows() ? new(Wsl, [.. pasta is null ? Array.Empty<string>() : ["--cd", pasta], "-e", .. comando]) : new(comando[0], comando[1..]);

    // Na primeira vez o WSL pode demorar a ligar, e a pessoa pode instalar o que falta: o "não" vale por um minuto
    internal static bool ComBubblewrap()
    {
        lock (Vez)
        {
            if (!_comBubblewrap && DateTime.UtcNow - _perguntado > TimeSpan.FromMinutes(1))
            {
                _comBubblewrap = Responde(DoLinux(["timeout", "-k", "1", "15", "bwrap", "--unshare-all", "--new-session", "--ro-bind", "/", "/", "prlimit", "--nproc=4096", "true"]));
                _perguntado = DateTime.UtcNow;
            }
            return _comBubblewrap;
        }
    }

    private static bool Responde(ProcessStartInfo inicio)
    {
        (inicio.CreateNoWindow, inicio.RedirectStandardInput, inicio.RedirectStandardOutput, inicio.RedirectStandardError) = (true, true, true, true);
        try
        {
            using var processo = Process.Start(inicio)!;
            processo.StandardInput.Close();
            _ = processo.StandardOutput.ReadToEndAsync();
            _ = processo.StandardError.ReadToEndAsync();
            if (processo.WaitForExit(TimeSpan.FromSeconds(SegundosParaResponder)))
                return processo.ExitCode == 0;
            processo.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // não está instalado
        }
        return false;
    }
}
