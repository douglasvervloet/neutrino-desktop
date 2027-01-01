using System.Text;
using System.Text.RegularExpressions;

namespace NeutrinoDesktop;

/// <summary>O que cada arquivo de código oferece (classes, funções e tabelas), para o modelo saber o que já existe sem ler o projeto inteiro.</summary>
public static partial class MapaDoProjeto
{
    private const int LetrasDoMapa = 7000, LetrasPorLinha = 160;

    private static readonly HashSet<string> DeCodigo = [".cs", ".py", ".js", ".ts", ".tsx", ".jsx", ".mjs", ".java", ".kt", ".go", ".rs", ".php", ".rb", ".sql", ".c", ".h", ".cpp", ".hpp", ".cc", ".swift", ".dart", ".fs", ".vb"];

    [GeneratedRegex(@"^\s*(?:(?:public|internal|protected)\s.*|(?:abstract |sealed |static |partial )*(?:class|record|struct|interface|enum)\s+\w.*|(?:async )?def\s+\w.*|(?:export\s.*|(?:async )?function\s+\w.*)|(?:pub )?(?:async )?fn\s+\w.*|(?:pub )?(?:trait|impl)\b.*|(?:override |suspend |private )*(?:fun|func)\s.*|type\s+\w+\s+(?:struct|interface)\b.*|(?:data |final |open )(?:class|interface)\s.*|.*\bCREATE TABLE\b.*)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex Declara();

    public static bool EhCodigo(string nome) => DeCodigo.Contains(Path.GetExtension(nome).ToLowerInvariant());

    /// <summary>Vazio quando o projeto não tem código ou não cabe: aí vale a lista de arquivos.</summary>
    public static string Fazer(IEnumerable<(string Nome, string Texto)> arquivos)
    {
        var mapa = new StringBuilder();
        foreach (var (nome, texto) in arquivos)
        {
            string[] linhas = texto.Split('\n');
            mapa.Append($"{nome} ({linhas.Length} linhas)\n");
            for (int i = 0; i < linhas.Length; i++)
                if (Declara().IsMatch(linhas[i]))
                {
                    string linha = linhas[i].Trim().TrimEnd('{').TrimEnd();
                    mapa.Append($"  {i + 1}: {(linha.Length > LetrasPorLinha ? linha[..LetrasPorLinha] + "…" : linha)}\n");
                }
            if (mapa.Length > LetrasDoMapa)
                return "";
        }
        return mapa.ToString();
    }
}
