using System.Text.RegularExpressions;

namespace JuniorN;

/// <summary>Uma cópia do programa ainda gravaria no banco de verdade, se ele fica num servidor. Por isso um projeto assim não é aberto nem testado.</summary>
public static partial class DadosDeVerdade
{
    private const int MaiorArquivo = 1 << 20;
    private static readonly string[] Finais = [".cs", ".vb", ".fs", ".cshtml", ".razor", ".py", ".js", ".mjs", ".cjs", ".ts", ".tsx", ".java", ".kt", ".kts", ".gradle", ".go", ".mod", ".rs", ".php", ".rb", ".json", ".config", ".settings", ".xml", ".yml", ".yaml", ".properties", ".ini", ".toml", ".ps1", ".sh", ".asp", ".prisma", ".csproj", ".vbproj", ".fsproj", ".props"];

    // Classes e variáveis; pacotes do .NET e do Node; a escolha do banco numa configuração; drivers de Python, Go, Ruby e PHP; endereços; texto de conexão
    [GeneratedRegex(@"\b(UseSqlServer|UseNpgsql|UseMySQL|UseOracle|SqlConnection|NpgsqlConnection|MySqlConnection|OracleConnection|OdbcConnection|OleDbConnection|MongoClient|Invoke-Sqlcmd|ADODB\.Connection|DATABASE_URL|DB_HOST|PGHOST)\b"
        + @"|""(Microsoft\.EntityFrameworkCore\.SqlServer|Microsoft\.Data\.SqlClient|System\.Data\.SqlClient|Npgsql[\w.]*|Oracle\.[\w.]+|MySql[\w.]+|Pomelo\.[\w.]+|MongoDB\.[\w.]+)""|""(pg|postgres|mysql2?|mariadb|mssql|mongodb|mongoose|oracledb|tedious)""\s*:"
        + @"|django\.db\.backends\.(?!sqlite3)|\b(dialect|client|adapter|ENGINE)['""]?\s*(:|(?<![=!<>])=(?!=))\s*['""](pg|postgres(ql)?|mysql2?|mariadb|mssql|sqlserver|oracle(db)?|mongodb)['""]"
        + @"|\b(provider|type)['""]?\s*(:|(?<![=!<>])=(?!=))\s*['""](postgres(ql)?|mysql2?|mariadb|mssql|sqlserver|mongodb)['""]|(?m:^\s*(adapter|dialect|type|provider)\s*:\s*(postgres(ql)?|mysql2?|mariadb|mssql|sqlserver)\s*$)"
        + @"|(require\(|import\(|from\s+|\bgem\s+)['""](pg|postgres|mysql2?|mariadb|mssql|mongodb|mongoose|oracledb)['""]|\b(psycopg2?|asyncpg|pymongo|aiomysql|mysqlclient|MySQLdb|pymssql|pyodbc|pymysql|oracledb|cx[_-]Oracle|mysql[.-]connector)\b"
        + @"|lib/pq\b|jackc/pgx|go-sql-driver/mysql|go-mssqldb|gorm\.io/driver/(?!sqlite)|\b(mysqli|pg_connect|oci_connect|sqlsrv_connect)\b|['""](mysql|pgsql|sqlsrv|oci|dblib):(?=\w+=)"
        + @"|\b(postgres(ql)?|mysql|mariadb|mongodb(\+srv)?|sqlserver|mssql|oracle)(\+\w+)?://|\bjdbc:(?!sqlite|h2)"
        // "Server=...;Database=...", em qualquer ordem, e o "host=... dbname=..." do PostgreSQL: só como texto, e não como código
        + @"|['"">=](?=(?:\s*[\w ]+=[^;""'<\r\n]*;)*\s*(Server|Data Source|Host)\s*=)(?=(?:\s*[\w ]+=[^;""'<\r\n]*;)*\s*(Database|Initial Catalog|User Id|Uid|Username|Integrated Security|Trusted_Connection)\s*=)"
        + @"|['""](?=[^'""\r\n]*\bhost=)[^'""\r\n]*\bdbname=", RegexOptions.IgnoreCase)]
    private static partial Regex NumServidor();

    /// <summary>O arquivo que fala de um banco num servidor; nulo quando não há nenhum.</summary>
    public static string? Onde(string raiz, IEnumerable<FileInfo> arquivos) => arquivos
        .Where(a => a.Length < MaiorArquivo && (Finais.Contains(a.Extension.ToLowerInvariant()) || a.Name.StartsWith(".env") || a.Name is "requirements.txt" or "Gemfile" or "Pipfile") && a.Name != "package-lock.json" && NumServidor().IsMatch(File.ReadAllText(a.FullName)))
        .Select(a => Path.GetRelativePath(raiz, a.FullName)).FirstOrDefault();
}
