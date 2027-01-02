using System.Diagnostics;
using System.Text;

namespace DevJR;

/// <summary>O que a pessoa faz na pasta pelo aplicativo: editar um arquivo, escrever as regras e gravar o trabalho no Git.</summary>
public sealed partial class Projeto
{
    private const int LetrasDasRegras = 6000, MaiorNoEditor = 400 * 1024;
    private static readonly string[] ArquivosDeRegras = ["DEVJR.md", "JUNIOR.md", "NEUTRINO.md", "AGENTS.md"];
    private static readonly TimeSpan PrazoDoGit = TimeSpan.FromSeconds(30);

    private static ResultadoDaAcao ListaDeArquivos(string raiz) =>
        new(true, "", Arquivos: [.. Arquivos(new DirectoryInfo(raiz)).Where(a => a.Length < MaiorNoEditor).Take(MaximoDeArquivos).Select(a => Relativo(raiz, a.FullName))]);

    private static ResultadoDaAcao TextoInteiro(string arquivo) =>
        !File.Exists(arquivo) ? new(false, "o arquivo não existe") : new FileInfo(arquivo).Length > MaiorNoEditor ? new(false, "o arquivo é grande demais para o editor") : new(true, LerTexto(arquivo));

    /// <summary>"Antigo" é o texto que a pessoa abriu: se o arquivo mudou no disco depois disso, nada é gravado por cima.</summary>
    private static ResultadoDaAcao GravarDaPessoa(string raiz, AcaoNoProjeto acao)
    {
        string arquivo = Resolver(raiz, acao.Caminho);
        bool existe = File.Exists(arquivo);
        if (existe && LerTexto(arquivo) != acao.Antigo.ReplaceLineEndings("\n"))
            return new(false, "O arquivo mudou no disco. Abra de novo antes de editar.");
        byte[] conteudo = Conteudo(arquivo, existe, acao.Texto);
        Directory.CreateDirectory(Path.GetDirectoryName(arquivo)!);
        File.WriteAllBytes(arquivo, conteudo);
        return new(true, "gravado");
    }

    /// <summary>No VS Code, na linha; sem ele, mostra o arquivo na pasta. Nunca abre pelo tipo do arquivo, que poderia executá-lo.</summary>
    private static ResultadoDaAcao AbrirFora(string raiz, string arquivo, int linha)
    {
        if (!File.Exists(arquivo))
            return new(false, "o arquivo não existe");
        string? code = Linguagens.Onde(raiz, "code");
        if (code is not null && OperatingSystem.IsWindows())
            code = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(code))!, "Code.exe");     // o code.cmd passaria o nome do arquivo pelo terminal
        bool noEditor = code is not null && File.Exists(code) && !code.StartsWith(raiz, Comparacao);
        var inicio = noEditor ? new ProcessStartInfo(code!, ["-g", $"{arquivo}:{Math.Max(1, linha)}"])
            : OperatingSystem.IsWindows() ? new ProcessStartInfo("explorer.exe", $"/select,\"{arquivo}\"") : new ProcessStartInfo("xdg-open", [Path.GetDirectoryName(arquivo)!]);
        inicio.WorkingDirectory = Configuracao.Pasta;
        Process.Start(inicio)?.Dispose();
        return new(true, noEditor ? "" : "Mostrado na pasta.");
    }

    /// <summary>As regras que valem para todo pedido nesta pasta.</summary>
    private static ResultadoDaAcao Regras(string raiz)
    {
        string? arquivo = ArquivosDeRegras.Select(n => Path.Combine(raiz, n)).FirstOrDefault(File.Exists);
        string texto = arquivo is null ? "" : LerTexto(Resolver(raiz, Path.GetFileName(arquivo))).Trim();
        return new(true, texto.Length > LetrasDasRegras ? texto[..LetrasDasRegras] : texto, Arquivos: [Path.GetFileName(arquivo) ?? ArquivosDeRegras[0]]);
    }

    /// <summary>Uma pasta que estava vazia quando foi escolhida ganha o comando assim que dá para saber qual é.</summary>
    private ResultadoDaAcao ComandoDaPasta(PastaDeProjeto pasta)
    {
        lock (config)
        {
            if (pasta.Comando == "" && pasta.Conferir && Linguagens.Comando(pasta.Caminho) is not "" and var comando && Linguagens.FaltaInstalar(pasta.Caminho, comando) == "")
            {
                pasta.Comando = comando;
                config.Salvar();
            }
            return new(true, pasta.Comando);
        }
    }

    // ---------- Git ----------

    private static async Task<ResultadoDaAcao> IniciarGitAsync(string raiz, CancellationToken cancelado)
    {
        if (Linguagens.FaltaInstalar(raiz, "git") != "")
            return new(false, "O Git não está instalado.");
        var (codigo, _) = await GitAsync(raiz, cancelado, "rev-parse", "--is-inside-work-tree");
        if (codigo == 0)
            return new(true, "");
        (codigo, string texto) = await GitAsync(raiz, cancelado, "init");
        return new(codigo == 0, codigo == 0 ? "" : texto);
    }

    /// <summary>Grava só os arquivos que este pedido mudou. O que a pessoa já tinha separado para gravar continua separado.</summary>
    private static async Task<ResultadoDaAcao> GravarNoGitAsync(string raiz, string pedido, string mensagem, CancellationToken cancelado)
    {
        string[] mudados = [.. LerMudancas(Path.Combine(Copias, pedido)).Keys.Where(a => File.Exists(Resolver(raiz, a)))];
        if (mudados.Length == 0)
            return new(true, "nada");
        var (_, ignorados) = await GitAsync(raiz, cancelado, ["check-ignore", "--", .. mudados]);
        string[] fora = ignorados.Split('\n');
        mudados = [.. mudados.Where(a => !fora.Contains(a))];
        if (mudados.Length == 0)
            return new(true, "nada");
        var (codigo, texto) = await GitAsync(raiz, cancelado, ["add", "--", .. mudados]);
        if (codigo != 0)
            return new(false, texto);
        (codigo, _) = await GitAsync(raiz, cancelado, ["diff", "--cached", "--quiet", "--", .. mudados]);
        if (codigo == 0)
            return new(true, "nada");
        (codigo, texto) = await GitAsync(raiz, cancelado, ["commit", "-q", "-m", mensagem, "--only", "--", .. mudados]);
        return new(codigo == 0, codigo == 0 ? "gravado" : texto);
    }

    // Os ganchos ficam desligados: um projeto pode guardá-los numa pasta comum, onde o modelo escreve, e eles rodariam sem a pessoa saber
    private static async Task<(int Codigo, string Texto)> GitAsync(string raiz, CancellationToken cancelado, params string[] argumentos)
    {
        var (codigo, venceu, texto) = await AcompanharAsync(PedidoDoGit(raiz, argumentos), PrazoDoGit, null, cancelado);
        return venceu ? (-1, "O Git demorou demais.") : (codigo, texto);
    }

    private static ProcessStartInfo PedidoDoGit(string raiz, string[] argumentos)
    {
        var inicio = new ProcessStartInfo("git", ["-c", "core.hooksPath=/dev/null", "-c", "core.fsmonitor=false", "-c", "core.quotePath=false", "-c", "core.safecrlf=false", .. argumentos]) { WorkingDirectory = raiz };
        inicio.Environment["GIT_TERMINAL_PROMPT"] = "0";
        inicio.Environment["GIT_LITERAL_PATHSPECS"] = "1";
        return inicio;
    }
}
