using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace DevJR;

/// <summary>
/// Roda um programa no AppContainer, o isolamento do próprio Windows: ele só grava na pasta dada, não lê os arquivos da pessoa, não usa a rede nem mexe em outros programas.
/// O .NET não sabe abrir um programa assim; quem abre é uma segunda cópia deste executável (<see cref="Abrir"/>).
/// </summary>
[SupportedOSPlatform("windows")]
public static class AreaIsolada
{
    private const string Opcao = "--na-area-isolada", SoProtegido = "Protegido-", SemAPessoa = "Protegido-sem-a-pessoa-";
    private const uint SemJanelaPreta = 0x08000000, AmbienteUnicode = 0x400, ComAtributos = 0x80000, SempreEsperar = uint.MaxValue, TodosOsAcessos = 0x10000000;
    private const int UsarSaidas = 0x100, MaximoDeProgramas = 20;
    /// <summary>STATUS_DLL_INIT_FAILED: o Windows desistiu antes da primeira linha do programa. Acontece com os do MSYS2, como o Perl que vem com o Git.</summary>
    public const int NemComecou = unchecked((int)0xC0000142);
    /// <summary>O código devolvido quando o isolamento falhou e o programa nem começou.</summary>
    public const int NaoAbriu = 0x4E4F;
    private const nint DoIsolamento = 0x20009, DasSaidas = 0x20002, DoGrupo = 0x2000D;
    private const long MaiorParaOlhar = 30L << 20;      // o do próprio Node tem 75 MB, e não é do projeto
    private const long MaiorMemoria = 1L << 30, MaiorMemoriaDoPrograma = 3L << 30;

    // O script não recebe as outras variáveis do ambiente, onde pode haver chaves e senhas
    private static readonly string[] DoSistema = ["SystemRoot", "windir", "SystemDrive", "ComSpec", "PATHEXT", "ProgramFiles", "ProgramFiles(x86)", "ProgramW6432", "CommonProgramFiles", "ProgramData", "PUBLIC", "OS", "NUMBER_OF_PROCESSORS", "PROCESSOR_ARCHITECTURE"];
    private static readonly string[] DaCasa = ["USERPROFILE", "HOME", "APPDATA", "LOCALAPPDATA", "TEMP", "TMP"];

    /// <summary>Faz o programa abrir isolado, gravando só na pasta dele e numa casa vazia ao lado. As permissões somem com as pastas; o devolvido apaga o registro do isolamento.</summary>
    public static IDisposable Levar(ProcessStartInfo inicio)
    {
        string nome = $"DevJR-{Guid.NewGuid():N}", lugar = inicio.WorkingDirectory;
        if (CreateAppContainerProfile(nome, nome, nome, 0, 0, out nint sid) is not 0 and var erro)
            throw new Win32Exception(erro);
        try
        {
            foreach (string caminho in new[] { lugar, Casa(lugar) })
            {
                var pasta = Directory.CreateDirectory(caminho);
                var permissoes = pasta.GetAccessControl();
                permissoes.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid), FileSystemRights.Modify, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                pasta.SetAccessControl(permissoes);
            }
        }
        catch
        {
            DeleteAppContainerProfile(nome);
            throw;
        }
        finally
        {
            FreeSid(sid);
        }
        PorNaFrente(inicio, [Opcao, lugar, nome, inicio.FileName]);
        return new Registro(nome);
    }

    /// <summary>
    /// Um isolamento menor, para os programas: eles leem o computador e usam a rede, mas só gravam na pasta dada e na casa vazia ao lado.
    /// É o nível baixo de integridade do Windows, o mesmo das páginas de um navegador.
    /// </summary>
    public static void LevarProtegido(ProcessStartInfo inicio, string? area)
    {
        string lugar = Path.GetFullPath(inicio.WorkingDirectory);
        foreach (string caminho in new[] { lugar, Casa(lugar) })
            DeixarGravar(caminho);
        inicio.Environment.TryGetValue("NODE_PATH", out string? node);
        // Sem a identidade da pessoa ele também não encerra os programas dela, mas não lê nada do perfil: só serve quando o que ele usa está fora de lá
        string perfil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + Path.DirectorySeparatorChar;
        bool usaOPerfil = new[] { lugar, inicio.FileName, node ?? "" }.Any(c => c.StartsWith(perfil, StringComparison.OrdinalIgnoreCase))
            || Path.GetFileName(inicio.FileName).StartsWith("python", StringComparison.OrdinalIgnoreCase) && Directory.Exists(BibliotecasDoPython);
        PorNaFrente(inicio, [Opcao, lugar, (usaOPerfil || PedeAPessoa(inicio) ? SoProtegido : SemAPessoa) + (area ?? $"DevJR-{Guid.NewGuid():N}"), inicio.FileName]);
    }

    // Windows Forms, VB .NET e outros programas marcados com STAThread usam o COM, que não abre sem a identidade da pessoa
    private static bool PedeAPessoa(ProcessStartInfo inicio) => inicio.ArgumentList.Prepend(inicio.FileName).Take(2)
        .Where(a => Path.GetExtension(a).ToLowerInvariant() is ".dll" or ".exe").Select(a => Path.GetFullPath(a, inicio.WorkingDirectory))
        .Any(a => new FileInfo(a) is { Exists: true, Length: < MaiorParaOlhar } && File.ReadAllBytes(a).AsSpan().IndexOf("STAThreadAttribute"u8) >= 0);

    private static void DeixarGravar(string caminho)
    {
        var pasta = Directory.CreateDirectory(caminho);
        using var pessoa = WindowsIdentity.GetCurrent();
        // Sem o controle total, o Windows não deixa mudar o nível da pasta
        var permissoes = pasta.GetAccessControl();
        permissoes.AddAccessRule(new FileSystemAccessRule(DestaEntrada, FileSystemRights.Modify, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        permissoes.AddAccessRule(new FileSystemAccessRule(pessoa.User!, FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        pasta.SetAccessControl(permissoes);
        nint texto = Permissoes("S:(ML;OICI;NW;;;LW)");
        try
        {
            if (!GetSecurityDescriptorSacl(texto, out _, out nint nivel, out _))
                throw new Win32Exception();
            if (SetNamedSecurityInfoW(caminho, 1, 0x10, 0, 0, 0, nivel) is not 0 and var erro)
                throw new Win32Exception(erro);
        }
        finally
        {
            LocalFree(texto);
        }
    }

    private static nint Permissoes(string texto) => ConvertStringSecurityDescriptorToSecurityDescriptorW(texto, 1, out nint permissoes, 0) ? permissoes : throw new Win32Exception();

    private static void PorNaFrente(ProcessStartInfo inicio, string[] antes)
    {
        string[] tudo = [.. antes, .. inicio.ArgumentList];
        inicio.ArgumentList.Clear();
        foreach (string a in tudo)
            inicio.ArgumentList.Add(a);
        inicio.FileName = Environment.ProcessPath!;
        // A segunda cópia ainda não está isolada: não pode começar na pasta do teste, de onde o Windows carregaria bibliotecas
        inicio.WorkingDirectory = AppContext.BaseDirectory;
    }

    private sealed class Registro(string nome) : IDisposable
    {
        public void Dispose() => DeleteAppContainerProfile(nome);
    }

    private static string Casa(string pasta) => pasta + "-casa";

    /// <summary>A segunda cópia: abre o programa isolado, espera e devolve o código dele. Null quando não foi chamada para isso.</summary>
    public static int? Abrir(string[] argumentos)
    {
        if (argumentos is not [Opcao, var lugar, var nome, var programa, ..])
            return null;
        // O resto da linha vai como veio, já com as aspas certas
        string tudo = Environment.CommandLine, linha = tudo[(tudo.IndexOf(nome, StringComparison.Ordinal) + nome.Length)..].TrimStart();
        bool protegido = nome.StartsWith(SoProtegido, StringComparison.Ordinal), semAPessoa = nome.StartsWith(SemAPessoa, StringComparison.Ordinal);
        nint lista = 0, isolamento = Marshal.AllocHGlobal(24), saidas = Marshal.AllocHGlobal(24), grupos = Marshal.AllocHGlobal(8);
        try
        {
            nint grupo = Grupo(protegido ? MaiorMemoriaDoPrograma : MaiorMemoria);
            // SECURITY_CAPABILITIES sem nenhuma permissão a mais: nem rede
            Marshal.WriteIntPtr(isolamento, 0, protegido ? 0 : Sid(nome));
            Marshal.WriteIntPtr(isolamento, 8, 0);
            Marshal.WriteInt64(isolamento, 16, 0);
            nint[] trio = [GetStdHandle(-10), GetStdHandle(-11), GetStdHandle(-12)];
            for (int i = 0; i < trio.Length; i++)
            {
                SetHandleInformation(trio[i], 1, 1);      // o filho pode usar
                Marshal.WriteIntPtr(saidas, i * 8, trio[i]);
            }
            Marshal.WriteIntPtr(grupos, grupo);
            nint tamanho = 0;
            InitializeProcThreadAttributeList(0, 3, 0, ref tamanho);
            lista = Marshal.AllocHGlobal(tamanho);
            if (!InitializeProcThreadAttributeList(lista, 3, 0, ref tamanho)
                || !protegido && !UpdateProcThreadAttribute(lista, 0, DoIsolamento, isolamento, 24, 0, 0)
                || !UpdateProcThreadAttribute(lista, 0, DasSaidas, saidas, 24, 0, 0)
                || !UpdateProcThreadAttribute(lista, 0, DoGrupo, grupos, 8, 0, 0))
                throw new Win32Exception();
            var inicio = new Inicio { Tamanho = Marshal.SizeOf<Inicio>(), Area = protegido ? AreaSemTela(nome[(semAPessoa ? SemAPessoa : SoProtegido).Length..], null) : AreaSemTela($"DevJR-{Guid.NewGuid():N}", nome), Opcoes = UsarSaidas, Entrada = trio[0], Saida = trio[1], Erro = trio[2], Lista = lista };
            const uint Como = SemJanelaPreta | AmbienteUnicode | ComAtributos;
            Aberto aberto;
            if (protegido ? !CreateProcessAsUserW(NivelBaixo(semAPessoa), null, [.. linha, '\0'], semAPessoa ? SoDele() : 0, semAPessoa ? SoDele() : 0, true, Como, AmbienteDoPrograma(lugar), lugar, ref inicio, out aberto)
                : !CreateProcessW(programa, [.. linha, '\0'], 0, 0, true, Como, Ambiente(lugar), lugar, ref inicio, out aberto))
                throw new Win32Exception();
            WaitForSingleObject(aberto.Processo, SempreEsperar);
            GetExitCodeProcess(aberto.Processo, out int codigo);
            TerminateJobObject(grupo, 0);      // o que o script deixou aberto
            return codigo;
        }
        catch (Win32Exception e)
        {
            Console.Error.WriteLine("Não abriu isolado: " + e.Message);
            return NaoAbriu;
        }
    }

    private static nint Sid(string nome) => DeriveAppContainerSidFromAppContainerName(nome, out nint sid) is var erro && erro == 0 ? sid : throw new Win32Exception(erro);

    // As janelas que o script abrir ficam numa área de trabalho que ninguém vê; ela some com esta cópia
    private static nint AreaSemTela(string nome, string? perfil)
    {
        CriarArea(nome, perfil);
        return Marshal.StringToHGlobalUni(nome);
    }

    /// <summary>Se a área já existe, só a abre. "Perfil" é o isolamento do script que vai usá-la.</summary>
    internal static nint CriarArea(string nome, string? perfil)
    {
        using var pessoa = WindowsIdentity.GetCurrent();
        // O script (nível baixo, LW) só cria e usa janelas: não pode pôr esta área na frente da pessoa nem mudar as permissões dela
        string doTestado = $"(A;;0x200{(perfil is null ? "FF" : "C7")};;;{(perfil is null ? DestaEntrada : new SecurityIdentifier(Sid(perfil)))})";
        var seguranca = new Seguranca { Tamanho = Marshal.SizeOf<Seguranca>(), Permissoes = Permissoes($"D:(A;;GA;;;{pessoa.User}){doTestado}S:(ML;;NW;;;LW)") };
        nint area = CreateDesktopW(nome, 0, 0, 0, TodosOsAcessos, ref seguranca);
        int erro = Marshal.GetLastWin32Error();
        LocalFree(seguranca.Permissoes);
        return area != 0 ? area : throw new Win32Exception(erro);
    }

    // A mesma pessoa, sem os privilégios dela e no nível baixo: o Windows recusa gravar em tudo o que não for desse nível
    private static nint NivelBaixo(bool semAPessoa)
    {
        using var pessoa = WindowsIdentity.GetCurrent();
        if (!OpenProcessToken(-1, 0x8B, out nint meu) || !CreateRestrictedToken(meu, 1 | 4, semAPessoa ? 1 : 0, semAPessoa ? ComUmSid(pessoa.User!, 0) : 0, 0, 0, 0, 0, out nint menor))      // sem privilégios nem administrador
            throw new Win32Exception();
        if (!SetTokenInformation(menor, 25, ComUmSid(new SecurityIdentifier(WellKnownSidType.WinLowLabelSid, null), 0x20), 16))
            throw new Win32Exception();
        // O que ele criar e for usar depois tem de ser dele, e não da pessoa
        if (semAPessoa && (!GetSecurityDescriptorDacl(Permissoes(DeTodosDaEntrada), out _, out nint acessos, out _) || !SetTokenInformation(menor, 6, Apontar(acessos), 8)))
            throw new Win32Exception();
        return menor;
    }

    // SID_AND_ATTRIBUTES
    private static nint ComUmSid(SecurityIdentifier sid, long marcas)
    {
        byte[] letras = new byte[sid.BinaryLength];
        sid.GetBinaryForm(letras, 0);
        nint dados = Marshal.AllocHGlobal(16 + letras.Length);
        Marshal.WriteIntPtr(dados, dados + 16);
        Marshal.WriteInt64(dados, 8, marcas);
        Marshal.Copy(letras, 0, dados + 16, letras.Length);
        return dados;
    }

    private static nint Apontar(nint oque)
    {
        nint dados = Marshal.AllocHGlobal(8);
        Marshal.WriteIntPtr(dados, oque);
        return dados;
    }

    // Quem entrou no Windows nesta vez: o que sobra ao programa quando ele não é mais a pessoa
    private static readonly SecurityIdentifier DestaEntrada = LerDestaEntrada();

    private static SecurityIdentifier LerDestaEntrada()
    {
        nint dados = Marshal.AllocHGlobal(1024);
        if (!OpenProcessToken(-1, 8, out nint meu) || !GetTokenInformation(meu, 28, dados, 1024, out _))
            throw new Win32Exception();
        return new(Marshal.ReadIntPtr(dados, 8));      // TOKEN_GROUPS: a quantidade e o primeiro
    }

    private static string DeTodosDaEntrada => $"D:(A;;GA;;;{DestaEntrada})(A;;GA;;;SY)";

    // O processo criado também é dele: sem isto, ele não abriria nem a si mesmo
    private static nint SoDele()
    {
        nint dados = Marshal.AllocHGlobal(Marshal.SizeOf<Seguranca>());
        Marshal.StructureToPtr(new Seguranca { Tamanho = Marshal.SizeOf<Seguranca>(), Permissoes = Permissoes(DeTodosDaEntrada + "S:(ML;;NW;;;LW)") }, dados, false);
        return dados;
    }

    private static string BibliotecasDoPython => Environment.GetEnvironmentVariable("PYTHONUSERBASE") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Python");

    // As variáveis de que os programas precisam, sem as que costumam guardar senhas, e com a pasta pessoal vazia
    private static nint AmbienteDoPrograma(string lugar)
    {
        string[] comecos = ["DOTNET_", "ASPNETCORE_", "JAVA_", "JDK_", "GOROOT", "GOPATH", "GOMODCACHE", "GOFLAGS", "PYTHON", "NODE_", "HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "NO_PROXY"];
        string casa = Casa(lugar);
        var tudo = Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>().Select(v => (Nome: (string)v.Key, Valor: (string?)v.Value))
            .Where(v => DoSistema.Append("PATH").Append("PORT").Contains(v.Nome, StringComparer.OrdinalIgnoreCase)
                || comecos.Any(c => v.Nome.StartsWith(c, StringComparison.OrdinalIgnoreCase)) && !ProgramaProtegido.Segredo(v.Nome, v.Valor))
            .Concat(DaCasa.Select(n => (Nome: n, Valor: (string?)casa)))
            // O ASP.NET escreve também no registro de eventos do Windows, que é fora da pasta, e fecharia por não conseguir
            .Append((Nome: "HOMEDRIVE", Valor: casa[..2])).Append((Nome: "HOMEPATH", Valor: casa[2..]))
            .Append((Nome: "USERNAME", Valor: "pessoa")).Append((Nome: "Logging__EventLog__LogLevel__Default", Valor: "None"));
        // As bibliotecas que a pessoa instalou só para ela
        if (Environment.GetEnvironmentVariable("PYTHONUSERBASE") is null)
            tudo = tudo.Append((Nome: "PYTHONUSERBASE", Valor: BibliotecasDoPython));
        return Bloco(tudo);
    }

    private static nint Bloco(IEnumerable<(string Nome, string? Valor)> tudo) =>
        Marshal.StringToHGlobalUni(string.Concat(tudo.OrderBy(v => v.Nome, StringComparer.OrdinalIgnoreCase).Select(v => $"{v.Nome}={v.Valor}\0")) + "\0");

    private static nint Ambiente(string lugar)
    {
        string casa = Casa(lugar), sistema = Environment.SystemDirectory, windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string setePasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PowerShell", "7");
        var tudo = DoSistema.Select(n => (Nome: n, Valor: Environment.GetEnvironmentVariable(n))).Where(v => v.Valor is not null)
            .Concat(DaCasa.Select(n => (Nome: n, Valor: (string?)casa)))
            .Append((Nome: "PATH", Valor: string.Join(';', sistema, windows, Path.Combine(sistema, "Wbem"), Path.Combine(sistema, "WindowsPowerShell", "v1.0"), setePasta)))
            .Append((Nome: "USERNAME", Valor: "pessoa")).Append((Nome: "COMPUTERNAME", Valor: "TESTE"))
            // Sem isto, o 5.1 grava o cache dele na pasta do script
            .Append((Nome: "PSModuleAnalysisCachePath", Valor: Path.Combine(casa, "cache")));
        return Bloco(tudo);
    }

    // Um script que abre programas sem parar ou enche a memória não trava o computador, e tudo fecha com esta cópia
    private static nint Grupo(long maiorMemoria)
    {
        nint grupo = CreateJobObjectW(0, null);
        var limites = new Limites { Opcoes = 0x2000 | 0x8 | 0x200, Programas = MaximoDeProgramas, MemoriaDoGrupo = (nuint)maiorMemoria };
        if (!SetInformationJobObject(grupo, 9, ref limites, Marshal.SizeOf<Limites>()))
            throw new Win32Exception();
        // Nem as janelas e a área de transferência da pessoa, nem a resolução, os ajustes, a troca de área ou desligar o computador
        int tela = 0xFF;
        if (!SetInformationJobObject(grupo, 4, ref tela, sizeof(int)))
            throw new Win32Exception();
        return grupo;
    }

    /// <summary>JOBOBJECT_EXTENDED_LIMIT_INFORMATION</summary>
    private struct Limites
    {
        public long TempoDoProcesso, TempoDoGrupo;
        public uint Opcoes;
        public nuint MenorUso, MaiorUso;
        public uint Programas;
        public nuint Afinidade;
        public uint Prioridade, Agendamento;
        public ulong Leituras, Gravacoes, Outras, BytesLidos, BytesGravados, BytesOutros;
        public nuint MemoriaDoProcesso, MemoriaDoGrupo, PicoDoProcesso, PicoDoGrupo;
    }

    // O STARTUPINFOEX e o PROCESS_INFORMATION do Windows
    private struct Inicio
    {
        public int Tamanho;
        public nint Reservado, Area, Titulo;
        public int X, Y, Largura, Altura, Colunas, Linhas, Cores, Opcoes;
        public short Mostrar, TamanhoDoReservado;
        public nint Reservado2, Entrada, Saida, Erro, Lista;
    }

    private struct Seguranca { public int Tamanho; public nint Permissoes; public int Herdar; }

    private struct Aberto { public nint Processo, Linha; public int Id, IdDaLinha; }

    [DllImport("userenv.dll", CharSet = CharSet.Unicode)] private static extern int DeriveAppContainerSidFromAppContainerName(string nome, out nint sid);
    [DllImport("userenv.dll", CharSet = CharSet.Unicode)] private static extern int CreateAppContainerProfile(string nome, string titulo, string descricao, nint permissoes, int quantas, out nint sid);
    [DllImport("userenv.dll", CharSet = CharSet.Unicode)] private static extern int DeleteAppContainerProfile(string nome);
    [DllImport("advapi32.dll")] private static extern nint FreeSid(nint sid);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string texto, int versao, out nint permissoes, nint tamanho);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern nint CreateDesktopW(string nome, nint tela, nint modo, uint opcoes, uint acesso, ref Seguranca seguranca);
    [DllImport("kernel32.dll")] private static extern nint GetStdHandle(int qual);
    [DllImport("kernel32.dll")] private static extern bool SetHandleInformation(nint saida, uint quais, uint valor);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern nint CreateJobObjectW(nint seguranca, string? nome);
    [DllImport("kernel32.dll")] private static extern bool TerminateJobObject(nint grupo, uint codigo);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetInformationJobObject(nint grupo, int classe, ref Limites dados, int tamanho);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetInformationJobObject(nint grupo, int classe, ref int dados, int tamanho);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool InitializeProcThreadAttributeList(nint lista, int quantos, int opcoes, ref nint tamanho);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool UpdateProcThreadAttribute(nint lista, uint opcoes, nint qual, nint valor, nint tamanho, nint antes, nint devolvido);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessW(string? programa, char[] linha, nint seguranca, nint segurancaDaLinha, bool herdar, uint opcoes, nint ambiente, string? pasta, ref Inicio inicio, out Aberto aberto);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateProcessAsUserW(nint quem, string? programa, char[] linha, nint seguranca, nint segurancaDaLinha, bool herdar, uint opcoes, nint ambiente, string? pasta, ref Inicio inicio, out Aberto aberto);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(nint processo, uint acesso, out nint quem);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool CreateRestrictedToken(nint quem, uint opcoes, int quantosNegar, nint negar, int quantosTirar, nint tirar, int quantosLimitar, nint limitar, out nint menor);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool SetTokenInformation(nint quem, int qual, nint dados, int tamanho);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool GetTokenInformation(nint quem, int qual, nint dados, int tamanho, out int devolvido);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool GetSecurityDescriptorDacl(nint permissoes, out bool tem, out nint acessos, out bool padrao);
    [DllImport("advapi32.dll", SetLastError = true)] private static extern bool GetSecurityDescriptorSacl(nint permissoes, out bool tem, out nint nivel, out bool padrao);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] private static extern int SetNamedSecurityInfoW(string nome, int tipo, uint oque, nint dono, nint grupo, nint acessos, nint nivel);
    [DllImport("kernel32.dll")] private static extern nint LocalFree(nint memoria);
    [DllImport("kernel32.dll")] private static extern uint WaitForSingleObject(nint processo, uint prazo);
    [DllImport("kernel32.dll")] private static extern bool GetExitCodeProcess(nint processo, out int codigo);
}
