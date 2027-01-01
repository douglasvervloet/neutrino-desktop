using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>O que vai sair do computador, para a pessoa ver antes. "Topo" é a gravação mostrada: só ela e as de antes são enviadas.</summary>
public sealed record EnvioAoGitHub(bool Ok, string Motivo, string Projeto = "", bool Publico = false, string Base = "", string Ramo = "", string Topo = "",
    IReadOnlyList<string>? Gravacoes = null, IReadOnlyList<string>? Arquivos = null, IReadOnlyList<string>? Segredos = null, int ForaDoGit = 0, bool SemGitHub = false);

/// <summary>Baixar um projeto do GitHub e enviar o trabalho num ramo. A conta é a do Git do computador: o aplicativo não pede nem guarda senha.</summary>
public sealed partial class Projeto
{
    private const int LinhasDoEnvio = 300;
    private static readonly TimeSpan PrazoDaRede = TimeSpan.FromMinutes(10);
    private static readonly HttpClient Api = new() { Timeout = TimeSpan.FromSeconds(8) };

    // "dono/projeto", o endereço da página ou o que o botão Code do GitHub copia
    [GeneratedRegex(@"^(?:(?:https?://)?(?:www\.)?github\.com/|git@github\.com:|ssh://git@github\.com/)?([A-Za-z0-9][A-Za-z0-9-]{0,38})/([A-Za-z0-9._-]{1,100}?)(?:\.git)?(?:/(?:tree|blob|pull|issues)/.*)?/?$")]
    private static partial Regex EnderecoDoGitHub();

    [GeneratedRegex(@"^[A-Za-z0-9][A-Za-z0-9._/-]{0,99}$")]
    private static partial Regex RamoValido();

    [GeneratedRegex("^[0-9a-f]{40,64}$")]
    private static partial Regex GravacaoValida();

    [GeneratedRegex(@"(^|/)(\.env(\.(?!example$|sample$)[^/]*)?|id_(rsa|ed25519|ecdsa)|[^/]*\.(pem|key|pfx|p12)|credentials\.json|client_secret[^/]*\.json|secrets?\.(json|ya?ml))$", RegexOptions.IgnoreCase)]
    private static partial Regex PareceSegredo();

    private static string? NomeNoGitHub(string endereco) =>
        EnderecoDoGitHub().Match(endereco.Trim()) is { Success: true } achado && achado.Groups[2].Value is not ("." or "..") ? $"{achado.Groups[1].Value}/{achado.Groups[2].Value}" : null;

    /// <summary>Baixa o projeto para dentro da pasta escolhida, numa pasta nova com o nome dele.</summary>
    public async Task<(string Motivo, PastaDeProjeto? Pasta)> BaixarDoGitHubAsync(string endereco, Func<Task<string?>> escolherOnde, CancellationToken cancelado)
    {
        if (NomeNoGitHub(endereco) is not { } nome)
            return ("Escreva o endereço do GitHub, como dono/projeto", null);
        if (Linguagens.FaltaInstalar(Configuracao.Pasta, "git") != "")
            return ("O Git não está instalado.", null);
        if (await escolherOnde() is not { } onde)
            return ("", null);
        string destino = Path.Combine(onde, nome[(nome.IndexOf('/') + 1)..]);
        if (Directory.Exists(destino) || File.Exists(destino))
            return ("Já existe uma pasta com esse nome ali", null);
        bool pronto = false;
        try
        {
            var (codigo, _, erro) = await GitDaRedeAsync(onde, cancelado, "clone", "--", $"https://github.com/{nome}.git", destino);
            if (codigo != 0)
                return (MotivoDoGit(erro), null);
            pronto = true;
        }
        finally
        {
            if (!pronto)
                ApagarTeste(destino);     // não existia antes: é só o pedaço baixado
        }
        var pasta = Incluir(destino);
        lock (config)
        {
            pasta.Git = true;     // sem gravar no Git, não haveria o que enviar depois
            config.Salvar();
        }
        return ("", pasta);
    }

    /// <summary>Levanta o que o GitHub ainda não tem. Não envia nada. "Endereco" é para uma pasta que ainda não tem GitHub.</summary>
    public async Task<EnvioAoGitHub> VerEnvioAsync(string caminho, string endereco, CancellationToken cancelado)
    {
        if (Achar(caminho) is not { } pasta || !Directory.Exists(pasta.Caminho))
            return new(false, "A pasta não foi escolhida ou não existe mais");
        string raiz = pasta.Caminho;
        if (Linguagens.FaltaInstalar(raiz, "git") != "")
            return new(false, "O Git não está instalado.");
        var (codigo, topo, _) = await GitDaRedeAsync(raiz, cancelado, "rev-parse", "--verify", "-q", "HEAD");
        if (codigo != 0)
            return new(false, "Nada gravado no Git ainda. Ligue Gravar no Git nas opções da pasta");

        string remoto = (await GitDaRedeAsync(raiz, cancelado, "config", "--get", "remote.origin.url")).Saida;
        if (remoto == "")
        {
            if (endereco == "")
                return new(false, "", SemGitHub: true);
            if (NomeNoGitHub(endereco) is not { } novo)
                return new(false, "Escreva o endereço do GitHub, como dono/projeto");
            remoto = $"https://github.com/{novo}.git";     // a pasta só fica ligada a ele depois de um envio
        }
        if (NomeNoGitHub(remoto) is not { } nome)
            return new(false, "O Git desta pasta está ligado a outro site");

        (codigo, string refs, string erro) = await GitDaRedeAsync(raiz, cancelado, "ls-remote", "--symref", "--", remoto, "HEAD");
        if (codigo != 0)
            return new(false, MotivoDoGit(erro));
        string atual = (await GitDaRedeAsync(raiz, cancelado, "symbolic-ref", "--short", "-q", "HEAD")).Saida;
        string principal = Regex.Match(refs, @"^ref: refs/heads/(\S+)\s+HEAD", RegexOptions.Multiline).Groups[1].Value, daqui = topo;
        if (principal != "")
        {
            (codigo, _, erro) = await GitDaRedeAsync(raiz, cancelado, "fetch", "--no-tags", "--", remoto, $"refs/heads/{principal}");
            if (codigo != 0)
                return new(false, MotivoDoGit(erro));
            if ((await GitDaRedeAsync(raiz, cancelado, "merge-base", "FETCH_HEAD", topo)).Codigo != 0)
                return new(false, "O projeto do GitHub não tem nada em comum com esta pasta");
            daqui = $"FETCH_HEAD..{topo}";
        }
        string[] gravacoes = Linhas((await GitDaRedeAsync(raiz, cancelado, "log", "--format=%s", daqui, "--")).Saida);
        if (gravacoes.Length == 0)
            return new(false, "O GitHub já tem tudo o que foi gravado no Git");
        // De todas as gravações, e não só do resultado: um arquivo posto e depois apagado também iria
        string[] arquivos = [.. Linhas((await GitDaRedeAsync(raiz, cancelado, "log", "-m", "--name-only", "--format=", daqui, "--")).Saida).Distinct().Order()];
        int fora = Linhas((await GitDaRedeAsync(raiz, cancelado, "status", "--porcelain")).Saida).Length;
        return new(true, "", nome, await PublicoAsync(nome, cancelado), principal, principal == "" ? (atual == "" ? "main" : atual) : atual == principal ? "" : atual, topo,
            [.. gravacoes.Take(LinhasDoEnvio)], [.. arquivos.Take(LinhasDoEnvio)], [.. arquivos.Where(a => PareceSegredo().IsMatch(a))], fora);

        static string[] Linhas(string texto) => texto.Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Envia para o ramo exatamente o que a pessoa viu. Nunca por cima do principal, a não ser num projeto ainda vazio, e nunca à força.</summary>
    public async Task<ResultadoDaAcao> EnviarAoGitHubAsync(string caminho, string projeto, string ramo, string topo, CancellationToken cancelado)
    {
        if (Achar(caminho) is not { } pasta || !Directory.Exists(pasta.Caminho))
            return new(false, "A pasta não foi escolhida ou não existe mais");
        if (!RamoValido().IsMatch(ramo) || !GravacaoValida().IsMatch(topo) || (await GitDaRedeAsync(pasta.Caminho, cancelado, "check-ref-format", $"refs/heads/{ramo}")).Codigo != 0)
            return new(false, "Esse nome de ramo não pode ser usado");
        string remoto = (await GitDaRedeAsync(pasta.Caminho, cancelado, "config", "--get", "remote.origin.url")).Saida;
        bool semLigacao = remoto == "";
        if (semLigacao)
            remoto = $"https://github.com/{projeto}.git";
        if (NomeNoGitHub(remoto) != projeto)
            return new(false, "O endereço do GitHub desta pasta mudou. Abra de novo");
        var (codigo, refs, erro) = await GitDaRedeAsync(pasta.Caminho, cancelado, "ls-remote", "--symref", "--", remoto, "HEAD");
        if (codigo != 0)
            return new(false, MotivoDoGit(erro));
        if (Regex.IsMatch(refs, $@"^ref: refs/heads/{Regex.Escape(ramo)}\s", RegexOptions.Multiline))
            return new(false, "Esse é o ramo principal. Escolha outro nome");
        (codigo, _, erro) = await GitDaRedeAsync(pasta.Caminho, cancelado, "push", "--no-follow-tags", "--recurse-submodules=no", "--", remoto, $"{topo}:refs/heads/{ramo}");
        if (codigo != 0)
            return new(false, MotivoDoGit(erro));
        if (semLigacao)
            await GitDaRedeAsync(pasta.Caminho, cancelado, "remote", "add", "origin", remoto);
        return new(true, "");
    }

    // Sem entrar em conta nenhuma: o que o GitHub mostra a qualquer um é público
    private static async Task<bool> PublicoAsync(string nome, CancellationToken cancelado)
    {
#if DEBUG
        if (Environment.GetEnvironmentVariable("NEUTRINO_GITHUB_FALSO") is not null)
            return nome.StartsWith("publico");
#endif
        try
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Head, $"https://api.github.com/repos/{nome}");
            pedido.Headers.UserAgent.Add(new ProductInfoHeaderValue("neutrino-desktop", "1"));
            using var resposta = await Api.SendAsync(pedido, cancelado);
            return resposta.IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException && !cancelado.IsCancellationRequested)
        {
            return false;
        }
    }

    private static string MotivoDoGit(string erro) =>
        erro.Contains("could not read Username") || erro.Contains("Authentication failed") || erro.Contains("Permission denied") || erro.Contains("returned error: 403") ? "O GitHub não aceitou a conta do Git deste computador"
        : erro.Contains("not found", StringComparison.OrdinalIgnoreCase) || erro.Contains("does not exist") ? "Esse projeto não existe no GitHub ou a conta não tem acesso"
        : erro.Contains("Could not resolve host") || erro.Contains("Failed to connect") ? "Sem internet"
        : erro.Contains("[rejected]") ? "Esse ramo já existe no GitHub com outro trabalho. Escolha outro nome"
        : erro.Contains("GH013") || erro.Contains("push declined") ? "O GitHub recusou o envio pelas regras do projeto"
        : erro == "" ? "O Git demorou demais." : "O Git não conseguiu: " + (erro.Split('\n').FirstOrDefault(l => l.StartsWith("fatal:") || l.StartsWith("error:")) ?? erro.Split('\n')[0]);

    // A resposta e os avisos separados: um aviso do Git no meio de uma lista viraria nome de arquivo
    private static async Task<(int Codigo, string Saida, string Erro)> GitDaRedeAsync(string raiz, CancellationToken cancelado, params string[] argumentos)
    {
        var inicio = PedidoDoGit(raiz, argumentos);
        (inicio.CreateNoWindow, inicio.RedirectStandardInput, inicio.RedirectStandardOutput, inicio.RedirectStandardError) = (true, true, true, true);
        inicio.StandardOutputEncoding = inicio.StandardErrorEncoding = Encoding.UTF8;
        inicio.Environment["LC_ALL"] = "C";     // os motivos são reconhecidos pelo texto em inglês
        using var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelado);
        limite.CancelAfter(PrazoDaRede);
        try
        {
            processo.StandardInput.Close();
            Task<string> saida = processo.StandardOutput.ReadToEndAsync(limite.Token), erro = processo.StandardError.ReadToEndAsync(limite.Token);
            string escrito = await saida, avisos = await erro;
            await processo.WaitForExitAsync(limite.Token);
            return (processo.ExitCode, escrito.ReplaceLineEndings("\n").Trim(), avisos.ReplaceLineEndings("\n").Trim());
        }
        catch (OperationCanceledException) when (!cancelado.IsCancellationRequested)
        {
            return (-1, "", "");
        }
        finally
        {
            await Processos.EncerrarAsync(processo);
        }
    }
}
