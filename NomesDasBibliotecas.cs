using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace NeutrinoDesktop;

/// <summary>Quando o modelo inventa um nome do .NET, procura o certo nas bibliotecas que o projeto usa, neste computador. Só lê os nomes: não roda nada delas.</summary>
public static partial class NomesDasBibliotecas
{
    private const int MaximoDeErros = 15, NomesPorErro = 6, MaiorLista = 25, LetrasDoTipo = 3500, FormasDoMetodo = 3;
    private const double Parecido = .45, TipoParecido = .6;

    private sealed record Tipo(string Nome, string Completo, MetadataReader Leitor, TypeDefinition Definicao);

    [GeneratedRegex(@"(?:(?<arquivo>[^\s(][^(\n]*)\(\d+,\d+\): )?error (?<codigo>CS0234|CS0246|CS0103|CS1061|CS0117): (?<mensagem>.+)")]
    private static partial Regex NomeErrado();

    [GeneratedRegex("""["'‘’“”](?<nome>[\w.]+)(?:<[^"'‘’“”]*>)?["'‘’“”]""")]
    private static partial Regex EntreAspas();

    [GeneratedRegex(@"\bclass\s+\w+\s*:\s*(?<base>[\w.]+)")]
    private static partial Regex Herda();

    [GeneratedRegex(@"[A-Z]?[a-z]+|[A-Z]+(?![a-z])|\d+")]
    private static partial Regex Palavra();

    /// <summary>Uma linha por nome errado com os nomes que existem; vazio se o projeto não é .NET ou nada se parece.</summary>
    public static string Sugerir(string pasta, string erros)
    {
        var errados = NomeErrado().Matches(erros)
            .Select(e => (Codigo: e.Groups["codigo"].Value, Arquivo: e.Groups["arquivo"].Value.Trim(), Nomes: EntreAspas().Matches(e.Groups["mensagem"].Value).Select(n => n.Groups["nome"].Value).ToList()))
            .Where(e => e.Nomes.Count > 0).Take(MaximoDeErros).ToList();
        if (errados.Count == 0)
            return "";
        var abertas = new List<PEReader>();
        try
        {
            var tipos = Bibliotecas(pasta).SelectMany(b => TiposDe(b, abertas)).ToLookup(t => t.Nome, StringComparer.OrdinalIgnoreCase);
            var linhas = errados.SelectMany(e => e.Codigo is "CS1061" or "CS0117" && e.Nomes.Count > 1 ? Membros(tipos, e.Nomes[0], e.Nomes[1])
                : tipos[e.Nomes[0].Split('.')[^1]].Any() || e.Codigo != "CS0103" ? OndeExiste(tipos, e.Nomes[0], e.Codigo == "CS0234" ? e.Nomes.ElementAtOrDefault(1) : null) : DaClasseDeCima(tipos, pasta, e.Arquivo, e.Nomes[0])).Distinct();
            return string.Join('\n', linhas);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or BadImageFormatException or System.Xml.XmlException)
        {
            return "";     // é só uma ajuda: sem ela, o erro segue como veio
        }
        finally
        {
            abertas.ForEach(a => a.Dispose());
        }
    }

    /// <summary>O que um tipo tem, com o tipo de cada coisa, para o modelo consultar antes de escrever. O filtro procura também no que é herdado.</summary>
    public static string Mostrar(string pasta, string nome, string filtro)
    {
        var abertas = new List<PEReader>();
        try
        {
            var tipos = Bibliotecas(pasta).SelectMany(b => TiposDe(b, abertas)).ToLookup(t => t.Nome, StringComparer.OrdinalIgnoreCase);
            var achados = tipos[nome.Trim().Split('.')[^1].Split('<')[0]].DistinctBy(t => t.Completo).ToList();
            if (achados.Any(t => t.Completo.Equals(nome.Trim(), StringComparison.OrdinalIgnoreCase)))
                achados.RemoveAll(t => !t.Completo.Equals(nome.Trim(), StringComparison.OrdinalIgnoreCase));
            var partes = achados.Take(2).Select(t =>
            {
                string acima = BaseDe(t);
                var linhas = Assinaturas(tipos, t, filtro).Distinct().ToList();
                string texto = string.Join('\n', linhas);
                if (texto.Length > LetrasDoTipo)
                    texto = texto[..(texto.LastIndexOf('\n', LetrasDoTipo) is > 0 and var fim ? fim : LetrasDoTipo)] + "\n(há mais: use o filtro)";
                return $"{t.Completo}{(acima is "" or "System.Object" ? "" : $", herda de {acima}")}\n{(texto == "" ? "(nada com esse filtro)" : texto)}";
            });
            return string.Join("\n\n", partes);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or BadImageFormatException or System.Xml.XmlException)
        {
            return "";
        }
        finally
        {
            abertas.ForEach(a => a.Dispose());
        }
    }

    private static IEnumerable<string> Assinaturas(ILookup<string, Tipo> tipos, Tipo? tipo, string filtro)
    {
        bool Passa(string nome) => filtro == "" ? !nome.EndsWith("Changed") : nome.Contains(filtro, StringComparison.OrdinalIgnoreCase);
        for (int nivel = 0; tipo != null && nivel < 20; nivel++)
        {
            var (leitor, definicao) = (tipo.Leitor, tipo.Definicao);
            if (EhLista(tipo))
            {
                yield return "valores: " + string.Join(", ", definicao.GetFields().Select(f => leitor.GetString(leitor.GetFieldDefinition(f).Name)).Where(f => f != "value__"));
                yield break;
            }
            foreach (var p in definicao.GetProperties().Select(leitor.GetPropertyDefinition))
            {
                var (ler, mudar) = (p.GetAccessors().Getter, p.GetAccessors().Setter);
                string nome = leitor.GetString(p.Name);
                if (!ler.IsNil && Visivel(leitor.GetMethodDefinition(ler).Attributes) && Passa(nome))
                    yield return $"{p.DecodeSignature(NomesDeTipos.Um, null).ReturnType} {nome}{(mudar.IsNil || !Visivel(leitor.GetMethodDefinition(mudar).Attributes) ? " (só leitura)" : "")}";
            }
            var formas = new Dictionary<string, int>();     // o mesmo método com outros valores: bastam as primeiras
            foreach (var m in definicao.GetMethods().Select(leitor.GetMethodDefinition).Where(m => Visivel(m.Attributes)))
            {
                string nome = leitor.GetString(m.Name);
                if ((formas[nome] = formas.GetValueOrDefault(nome) + 1) > FormasDoMetodo)
                    continue;
                if (nome == ".ctor" ? nivel > 0 || filtro != "" : (m.Attributes & MethodAttributes.SpecialName) != 0 || !Passa(nome))
                    continue;
                var assinatura = m.DecodeSignature(NomesDeTipos.Um, null);
                string valores = string.Join(", ", assinatura.ParameterTypes);
                yield return nome == ".ctor" ? $"new {tipo.Nome}({valores})" : $"{((m.Attributes & MethodAttributes.Static) != 0 ? "static " : "")}{assinatura.ReturnType} {nome}({valores})";
            }
            foreach (var e in definicao.GetEvents().Select(leitor.GetEventDefinition).Select(e => leitor.GetString(e.Name)).Where(Passa))
                yield return $"event {e}";
            foreach (var f in definicao.GetFields().Select(leitor.GetFieldDefinition).Where(f => (f.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public && Passa(leitor.GetString(f.Name))))
                yield return $"{f.DecodeSignature(NomesDeTipos.Um, null)} {leitor.GetString(f.Name)}";
            string acima = BaseDe(tipo);
            tipo = filtro == "" || acima is "" or "System.Object" ? null : tipos[acima.Split('.')[^1]].FirstOrDefault(t => t.Completo == acima);
        }
    }

    /// <summary>Escreve o nome curto de cada tipo de uma assinatura.</summary>
    private sealed class NomesDeTipos : ISignatureTypeProvider<string, object?>
    {
        public static readonly NomesDeTipos Um = new();

        public string GetPrimitiveType(PrimitiveTypeCode tipo) => tipo switch
        {
            PrimitiveTypeCode.Boolean => "bool", PrimitiveTypeCode.Int32 => "int", PrimitiveTypeCode.Int64 => "long", PrimitiveTypeCode.String => "string",
            PrimitiveTypeCode.Object => "object", PrimitiveTypeCode.Void => "void", PrimitiveTypeCode.Double => "double", PrimitiveTypeCode.Single => "float",
            _ => tipo.ToString(),
        };
        public string GetTypeFromDefinition(MetadataReader leitor, TypeDefinitionHandle tipo, byte _) => leitor.GetString(leitor.GetTypeDefinition(tipo).Name).Split('`')[0];
        public string GetTypeFromReference(MetadataReader leitor, TypeReferenceHandle tipo, byte _) => leitor.GetString(leitor.GetTypeReference(tipo).Name).Split('`')[0];
        public string GetTypeFromSpecification(MetadataReader leitor, object? contexto, TypeSpecificationHandle tipo, byte _) => leitor.GetTypeSpecification(tipo).DecodeSignature(this, contexto);
        public string GetGenericInstantiation(string tipo, ImmutableArray<string> partes) => tipo == "Nullable" ? partes[0] + "?" : $"{tipo}<{string.Join(", ", partes)}>";
        public string GetSZArrayType(string tipo) => tipo + "[]";
        public string GetArrayType(string tipo, ArrayShape forma) => $"{tipo}[{new string(',', forma.Rank - 1)}]";
        public string GetByReferenceType(string tipo) => "ref " + tipo;
        public string GetPointerType(string tipo) => tipo + "*";
        public string GetPinnedType(string tipo) => tipo;
        public string GetModifiedType(string modificador, string tipo, bool obrigatorio) => tipo;
        public string GetFunctionPointerType(MethodSignature<string> assinatura) => "delegate*";
        public string GetGenericMethodParameter(object? contexto, int qual) => "T" + qual;
        public string GetGenericTypeParameter(object? contexto, int qual) => "T" + qual;
    }

    private static IEnumerable<string> OndeExiste(ILookup<string, Tipo> tipos, string nome, string? espacoErrado)
    {
        var achados = tipos[nome.Split('.')[^1]].Select(t => t.Completo).Distinct().Take(NomesPorErro).ToList();
        if (achados.Count == 0)
        {
            var parecidos = tipos.Select(t => (Nome: t.Key, Nota: Semelhanca(t.Key, nome))).Where(t => t.Nota >= TipoParecido).OrderByDescending(t => t.Nota).Take(4).Select(t => t.Nome).ToList();
            if (parecidos.Count > 0)
                yield return $"{nome} não existe; parecidos: {string.Join(", ", parecidos)}";
            yield break;
        }
        string troca = achados.Count == 1 && espacoErrado != null ? $" (trocar_em_todos: antigo \"{espacoErrado}.{nome}\", texto \"{achados[0]}\")" : "";
        yield return $"{nome}: existe {string.Join(", ", achados)}{troca}";
    }

    // Um nome solto numa tela costuma ser uma propriedade herdada escrita errado: procura na classe de que ela herda
    private static IEnumerable<string> DaClasseDeCima(ILookup<string, Tipo> tipos, string pasta, string arquivo, string nome)
    {
        string caminho = Path.Combine(pasta, arquivo);
        return File.Exists(caminho) && Herda().Match(File.ReadAllText(caminho)) is { Success: true } herda ? Membros(tipos, herda.Groups["base"].Value, nome) : [];
    }

    private static IEnumerable<string> Membros(ILookup<string, Tipo> tipos, string nome, string membro)
    {
        foreach (var tipo in tipos[nome.Split('.')[^1]].DistinctBy(t => t.Completo).Take(3))
        {
            var todos = NomesDe(tipos, tipo);
            bool lista = EhLista(tipo) && todos.Count <= MaiorLista;
            var achados = lista ? todos.ToList()
                : todos.Select(m => (Nome: m, Nota: Semelhanca(m, membro))).Where(m => m.Nota >= Parecido).OrderByDescending(m => m.Nota).Take(NomesPorErro).Select(m => m.Nome).ToList();
            yield return achados.Count > 0 ? $"{tipo.Completo} não tem {membro}; tem {string.Join(", ", achados)}" : $"{tipo.Completo} não tem {membro} nem nada parecido";
        }
    }

    private static bool EhLista(Tipo tipo) => BaseDe(tipo) == "System.Enum";

    // Os nomes públicos do tipo e dos tipos de que ele herda
    private static HashSet<string> NomesDe(ILookup<string, Tipo> tipos, Tipo? tipo)
    {
        var nomes = new HashSet<string>();
        for (int nivel = 0; tipo != null && nivel < 20; nivel++)
        {
            var (leitor, definicao) = (tipo.Leitor, tipo.Definicao);
            foreach (var m in definicao.GetMethods().Select(leitor.GetMethodDefinition).Where(m => Visivel(m.Attributes)))
                nomes.Add(leitor.GetString(m.Name));
            foreach (var f in definicao.GetFields().Select(leitor.GetFieldDefinition).Where(f => (f.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public))
                nomes.Add(leitor.GetString(f.Name));
            string acima = BaseDe(tipo);
            tipo = acima is "" or "System.Object" or "System.Enum" ? null : tipos[acima.Split('.')[^1]].FirstOrDefault(t => t.Completo == acima);
        }
        // get_Nome e add_Nome são a propriedade e o evento Nome; os construtores e os campos internos ficam fora
        return nomes.Where(n => !n.StartsWith('.') && n != "value__" && !n.StartsWith("op_"))
            .Select(n => n.StartsWith("get_") || n.StartsWith("set_") || n.StartsWith("add_") ? n[4..] : n.StartsWith("remove_") ? n[7..] : n).ToHashSet();
    }

    private static bool Visivel(MethodAttributes atributos) => (atributos & MethodAttributes.MemberAccessMask) == MethodAttributes.Public;

    private static string BaseDe(Tipo tipo)
    {
        var (leitor, acima) = (tipo.Leitor, tipo.Definicao.BaseType);
        if (acima.IsNil)
            return "";
        if (acima.Kind == HandleKind.TypeReference)
        {
            var r = leitor.GetTypeReference((TypeReferenceHandle)acima);
            return $"{leitor.GetString(r.Namespace)}.{leitor.GetString(r.Name)}";
        }
        if (acima.Kind != HandleKind.TypeDefinition)
            return "";
        var d = leitor.GetTypeDefinition((TypeDefinitionHandle)acima);
        return $"{leitor.GetString(d.Namespace)}.{leitor.GetString(d.Name)}";
    }

    // Metade pelas palavras em comum (ColumnHeader, ColumnHeaders), metade pelas letras na mesma ordem
    private static double Semelhanca(string a, string b)
    {
        if (a.Equals(b, StringComparison.OrdinalIgnoreCase))
            return 1;
        var (pa, pb) = (Palavras(a), Palavras(b));
        double palavras = pa.Count + pb.Count == 0 ? 0 : 2.0 * pa.Intersect(pb).Count() / (pa.Count + pb.Count);
        return (palavras + 1 - (double)Distancia(a.ToLowerInvariant(), b.ToLowerInvariant()) / Math.Max(a.Length, b.Length)) / 2;
    }

    private static HashSet<string> Palavras(string nome) => Palavra().Matches(nome).Select(p => p.Value.ToLowerInvariant().TrimEnd('s')).ToHashSet();

    // Quantas letras mudar para ir de um nome ao outro (Levenshtein)
    private static int Distancia(string a, string b)
    {
        int[] antes = [.. Enumerable.Range(0, b.Length + 1)], agora = new int[b.Length + 1];
        for (int i = 1; i <= a.Length; i++)
        {
            agora[0] = i;
            for (int j = 1; j <= b.Length; j++)
                agora[j] = Math.Min(Math.Min(agora[j - 1], antes[j]) + 1, antes[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            (antes, agora) = (agora, antes);
        }
        return antes[b.Length];
    }

    private static List<Tipo> TiposDe(string biblioteca, List<PEReader> abertas)
    {
        var arquivo = new PEReader(File.OpenRead(biblioteca));
        abertas.Add(arquivo);
        if (!arquivo.HasMetadata)
            return [];
        var leitor = arquivo.GetMetadataReader();
        return leitor.TypeDefinitions.Select(leitor.GetTypeDefinition).Where(t => (t.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public)
            .Select(t => (Definicao: t, Nome: leitor.GetString(t.Name).Split('`')[0]))
            .Select(t => new Tipo(t.Nome, $"{leitor.GetString(t.Definicao.Namespace)}.{t.Nome}", leitor, t.Definicao)).ToList();
    }

    private static IEnumerable<string> ListasDeBibliotecas(string pasta) =>
        Directory.EnumerateFiles(pasta, "project.assets.json", new EnumerationOptions { RecurseSubdirectories = true, MaxRecursionDepth = 5, IgnoreInaccessible = true });

    public static bool Preparado(string pasta) => ListasDeBibliotecas(pasta).Any();

    // O obj/project.assets.json, que o dotnet escreve ao restaurar, diz os pacotes e as partes do .NET que o projeto usa
    private static HashSet<string> Bibliotecas(string pasta)
    {
        var bibliotecas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string arquivo in ListasDeBibliotecas(pasta).Take(8))
        {
            using var json = JsonDocument.Parse(File.ReadAllBytes(arquivo));
            var pacotes = json.RootElement.GetProperty("packageFolders").EnumerateObject().Select(p => p.Name).ToList();
            foreach (var pacote in json.RootElement.GetProperty("targets").EnumerateObject().SelectMany(alvo => alvo.Value.EnumerateObject()))
                if (pacote.Value.TryGetProperty("compile", out var usadas))
                    foreach (var usada in usadas.EnumerateObject().Where(u => u.Name.EndsWith(".dll")))
                        if (pacotes.Select(p => Path.Combine(p, pacote.Name.ToLowerInvariant(), usada.Name)).FirstOrDefault(File.Exists) is { } caminho)
                            bibliotecas.Add(caminho);
            foreach (var alvo in json.RootElement.GetProperty("project").GetProperty("frameworks").EnumerateObject())
                if (alvo.Value.TryGetProperty("frameworkReferences", out var partes) && alvo.Value.TryGetProperty("runtimeIdentifierGraphPath", out var sdk))
                    foreach (var parte in partes.EnumerateObject())
                        bibliotecas.UnionWith(DoDotnet(Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sdk.GetString()!)!, "..", "..", "packs")), pacotes, parte.Name, alvo.Name));
        }
        return bibliotecas;
    }

    // "Microsoft.WindowsDesktop.App.WindowsForms" em net10.0: as do perfil WindowsForms, na versão 10 mais nova
    private static IEnumerable<string> DoDotnet(string packs, List<string> pacotes, string parte, string alvo)
    {
        string[] nomes = parte.Split(".App.");
        string nome = nomes.Length > 1 ? nomes[0] + ".App.Ref" : parte + ".Ref", perfil = nomes.Length > 1 ? nomes[1] : "";
        string numero = alvo.Split('-')[0].Replace("net", "");
        var pasta = pacotes.Select(p => Path.Combine(p, nome.ToLowerInvariant())).Prepend(Path.Combine(packs, nome)).Where(Directory.Exists).SelectMany(Directory.EnumerateDirectories)
            .Where(d => Version.TryParse(Path.GetFileName(d), out _) && Path.GetFileName(d).StartsWith(numero + ".")).MaxBy(d => Version.Parse(Path.GetFileName(d)));
        string lista = Path.Combine(pasta ?? "", "data", "FrameworkList.xml");
        if (pasta == null || !File.Exists(lista))
            return [];
        return XDocument.Load(lista).Root!.Elements("File")
            .Where(f => (string?)f.Attribute("Type") == "Managed" && (perfil == "" || f.Attribute("Profile") is not { } so || so.Value.Split(';').Contains(perfil)))
            .Select(f => Path.Combine(pasta, (string)f.Attribute("Path")!)).Where(File.Exists);
    }
}
