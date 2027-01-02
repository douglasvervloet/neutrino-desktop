using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;

namespace JuniorN;

/// <summary>
/// Um projeto que precisa ser montado antes de abrir (React com Vite ou Create React App): monta numa pasta à parte e serve o resultado.
/// O servidor de dados dele não está ligado, e a página não chega a nenhum outro: quem responde é o roteiro.
/// </summary>
public static partial class PaginaMontada
{
    private static readonly TimeSpan PrazoParaMontar = TimeSpan.FromMinutes(3);

    [GeneratedRegex(@"""(?<qual>vite|react-scripts)""\s*:")]
    private static partial Regex ComQue();

    // Estes usam o Vite por dentro, mas precisam do próprio servidor
    [GeneratedRegex(@"""(next|nuxt|astro|@sveltejs/kit|@angular/core|@remix-run/dev|@react-router/dev)""\s*:")]
    private static partial Regex ComServidorProprio();

    // quando GET /api/clientes responder 200 [{"id":1}]
    [GeneratedRegex(@"^\W*quando\s+(?<metodo>[A-Za-z]+)\s+(?<caminho>/\S*)\s+responder\s*(?<status>\d{3})?\s*(?<corpo>.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex Resposta();

    [GeneratedRegex(@"""version""\s*:\s*""(?<versao>\d+\.\d+\.\d+)")]
    private static partial Regex Versao();

    [GeneratedRegex(@"<head\b[^>]*>", RegexOptions.IgnoreCase)]
    private static partial Regex Cabeca();

    [GeneratedRegex(@"\.(js|mjs|css|map|png|jpe?g|gif|svg|webp|avif|ico|woff2?|ttf|mp4|mp3|wasm)$", RegexOptions.IgnoreCase)]
    private static partial Regex ArquivoDaPagina();

    public static bool Serve(string pacote) => File.ReadAllText(pacote) is var texto && ComQue().IsMatch(texto) && !ComServidorProprio().IsMatch(texto);

    /// <summary>Separa do roteiro as respostas que o servidor de mentira deve dar.</summary>
    public static (string[] Respostas, string Passos) Separar(string roteiro)
    {
        var linhas = roteiro.Split('\n').ToLookup(l => Resposta().IsMatch(l));
        return ([.. linhas[true]], string.Join('\n', linhas[false]));
    }

    public static async Task<ResultadoDaAcao> ComElaAsync(string raiz, string copia, string[] respostas, Func<string, Servidor, Task<ResultadoDaAcao>> usar, CancellationToken cancelado)
    {
        string qual = ComQue().Match(File.ReadAllText(Path.Combine(raiz, "package.json"))).Groups["qual"].Value, pronta = Path.Combine(copia, "montada");
        string programa = Path.Combine(raiz, "node_modules", qual, "bin", qual + ".js");
        if (!File.Exists(programa))
            return new(true, "as bibliotecas do projeto não estão instaladas: rode npm install na pasta dele. Siga sem abrir a página");
        // Antes da 4.0.2 ele não sabe montar noutra pasta, e trocaria a pasta build da pessoa
        if (qual == "react-scripts" && !(Versao().Match(File.ReadAllText(Path.Combine(raiz, "node_modules", qual, "package.json"))) is { Success: true } v && Version.Parse(v.Groups["versao"].Value) >= new Version(4, 0, 2)))
            return new(true, "esta versão do react-scripts não monta a página noutra pasta. Siga sem abrir a página");
        Directory.CreateDirectory(pronta);
        var inicio = new ProcessStartInfo("node", qual == "vite" ? [programa, "build", "--outDir", pronta, "--emptyOutDir", "--base", "/", "--logLevel", "warn"] : [programa, "build"])
        {
            WorkingDirectory = raiz, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        (inicio.Environment["BUILD_PATH"], inicio.Environment["PUBLIC_URL"], inicio.Environment["NO_COLOR"]) = (pronta, "/", "1");
        using var processo = Process.Start(inicio)!;
        Processos.FecharJunto(processo);
        processo.StandardInput.Close();
        Task<string> saida = processo.StandardOutput.ReadToEndAsync(cancelado), erro = processo.StandardError.ReadToEndAsync(cancelado);
        try
        {
            await processo.WaitForExitAsync(cancelado).WaitAsync(PrazoParaMontar, cancelado);
        }
        catch (TimeoutException)
        {
            return new(false, $"Montar a página passou de {PrazoParaMontar.TotalMinutes} minutos e foi encerrado");
        }
        finally
        {
            await Processos.EncerrarAsync(processo);
        }
        if (processo.ExitCode != 0 || !File.Exists(Path.Combine(pronta, "index.html")))
            return new(false, "A página não pôde ser montada:\n" + SaidaDoComando.Resumir((await saida + "\n" + await erro).Replace(raiz + Path.DirectorySeparatorChar, "")));

        await using var servidor = new Servidor(pronta, respostas);
        var r = await usar(await servidor.LigarAsync(cancelado), servidor);
        return servidor.SemResposta == "" ? r : r with { Texto = $"{r.Texto}\n\n(O servidor de dados não está ligado neste teste. A página pediu, e ninguém respondeu:\n{servidor.SemResposta}\nNo usar_telas, diga o que ele responderia com \"quando GET /caminho responder 200 JSON\".)".TrimStart() };
    }

    /// <summary>Entrega os arquivos montados, responde o que o roteiro combinou e anota o que ficou sem resposta.</summary>
    public sealed class Servidor : IAsyncDisposable
    {
        // Os pedidos para outro endereço vêm para cá, e o que escapar é barrado pela regra connect-src
        private const string FicarAqui = "<script>(()=>{const aqui=u=>{const x=new URL(u,location.href);return /^http/.test(x.protocol)&&x.origin!==location.origin?x.pathname+x.search:u};"
            + "const f=window.fetch;window.fetch=(u,o)=>!(u instanceof Request)?f(aqui(String(u)),o):aqui(u.url)===u.url?f(u,o):"
            + "u.arrayBuffer().then(b=>f(aqui(u.url),{method:u.method,headers:u.headers,signal:u.signal,...(b.byteLength?{body:b}:{}),...o}));"
            + "const a=XMLHttpRequest.prototype.open;XMLHttpRequest.prototype.open=function(m,u,...r){return a.call(this,m,aqui(String(u)),...r)}})()</script>";
        private readonly WebApplication _app;
        private readonly string _inicial;
        private readonly Dictionary<string, Queue<(int Status, string Corpo)>> _combinadas = [];
        private readonly ConcurrentDictionary<string, bool> _semResposta = new();

        public Servidor(string pasta, string[] respostas)
        {
            string html = File.ReadAllText(Path.Combine(pasta, "index.html"));
            var cabeca = Cabeca().Match(html);
            _inicial = html.Insert(cabeca.Index + cabeca.Length, FicarAqui);
            foreach (var m in respostas.Select(r => Resposta().Match(r.Trim())))
            {
                string chave = Chave(m.Groups["metodo"].Value, m.Groups["caminho"].Value);
                if (!_combinadas.TryGetValue(chave, out var fila))
                    _combinadas[chave] = fila = new();
                fila.Enqueue((m.Groups["status"].Success ? int.Parse(m.Groups["status"].Value) : 200, m.Groups["corpo"].Value.Trim()));
            }
            var construtor = WebApplication.CreateSlimBuilder();
            construtor.Logging.ClearProviders();
            construtor.WebHost.UseUrls("http://127.0.0.1:0");
            _app = construtor.Build();
            _app.Use(async (http, seguir) =>
            {
                http.Response.Headers.ContentSecurityPolicy = "connect-src 'self' data: blob:";
                if (http.Request.Path is { Value: "/" or "/index.html" })
                    await InicialAsync(http);
                else
                    await seguir(http);
            });
            _app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(pasta) });
            _app.Run(ResponderAsync);
        }

        public string SemResposta => string.Join('\n', _semResposta.Keys.Order());

        // Sem o servidor de dados, a falha dos pedidos não é defeito da página
        public bool FaltaDeServidor(string erro) => !_semResposta.IsEmpty && (erro.EndsWith("respondeu 503") || erro.StartsWith("Erro escrito no console"));

        public async Task<string> LigarAsync(CancellationToken cancelado)
        {
            await _app.StartAsync(cancelado);
            return _app.Urls.First() + "/";
        }

        private static string Chave(string metodo, string caminho)
        {
            string[] partes = caminho.Split('?', 2);
            return $"{metodo.ToUpperInvariant()} {Uri.UnescapeDataString(partes[0]).TrimEnd('/')}{(partes.Length > 1 && partes[1] != "" ? "?" + Uri.UnescapeDataString(partes[1].Replace('+', ' ')) : "")}";
        }

        private Task InicialAsync(HttpContext http)
        {
            http.Response.ContentType = "text/html; charset=utf-8";
            return http.Response.WriteAsync(_inicial);
        }

        private Task ResponderAsync(HttpContext http)
        {
            string caminho = http.Request.Path.ToUriComponent(), chave = Chave(http.Request.Method, caminho);
            // Primeiro a resposta combinada para esta busca (?q=a), depois a do endereço
            if (_combinadas.TryGetValue(Chave(http.Request.Method, caminho + http.Request.QueryString), out var fila) || _combinadas.TryGetValue(chave, out fila))
            {
                // A última vale para sempre: assim a lista pode mudar depois de gravar
                var (status, corpo) = default((int, string));
                lock (fila)
                    (status, corpo) = fila.Count > 1 ? fila.Dequeue() : fila.Peek();
                http.Response.StatusCode = status;
                if (status is 204 or 304)
                    return Task.CompletedTask;
                http.Response.ContentType = corpo.StartsWith('{') || corpo.StartsWith('[') || corpo.StartsWith('"') ? "application/json; charset=utf-8" : "text/plain; charset=utf-8";
                return http.Response.WriteAsync(corpo);
            }
            // Os endereços das telas são da própria página (React Router)
            if (HttpMethods.IsGet(http.Request.Method) && http.Request.Headers.Accept.ToString().Contains("text/html"))
                return InicialAsync(http);
            if (ArquivoDaPagina().IsMatch(http.Request.Path))
            {
                http.Response.StatusCode = 404;
                return Task.CompletedTask;
            }
            _semResposta[chave] = true;
            http.Response.StatusCode = 503;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => _app.DisposeAsync();
    }
}
