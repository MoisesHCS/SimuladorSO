namespace SimuladorSO;

/// <summary>Bloco de controle de arquivo (ou diretório).</summary>
public class Fcb
{
    public string Nome = "";
    public bool EhDiretorio;
    public int Inicio;               // primeiro bloco no disco (alocação contígua)
    public int Blocos;               // tamanho em blocos
    public Dictionary<string, Fcb> Filhos = new();
}

/// <summary>Entrada da tabela global de arquivos abertos.</summary>
public class EntradaAberta
{
    public Fcb Fcb = null!;
    public string Caminho = "";
    public int Posicao;              // posição atual, em blocos
}

/// <summary>
/// Sistema de arquivos em memória. Diretórios formam uma árvore. Cada arquivo
/// ocupa blocos contíguos (first fit) e tem tamanho fixo definido na criação.
/// Cada operação devolve (ok, mensagem) em vez de lançar exceção.
/// </summary>
public class SistemaArquivos
{
    public readonly Fcb Raiz = new() { Nome = "/", EhDiretorio = true };
    public readonly List<EntradaAberta> TabelaGlobal = new();
    private readonly bool[] usado;

    public SistemaArquivos(int blocosDisco) => usado = new bool[blocosDisco];

    private static string[] Partes(string caminho) => caminho.Split('/', StringSplitOptions.RemoveEmptyEntries);
    private static string Normalizar(string caminho) => "/" + string.Join("/", Partes(caminho));

    private Fcb? Buscar(string caminho)
    {
        var atual = Raiz;
        foreach (var nome in Partes(caminho))
        {
            if (!atual.EhDiretorio || !atual.Filhos.TryGetValue(nome, out var proximo)) return null;
            atual = proximo;
        }
        return atual;
    }

    private (Fcb? pai, string nome) BuscarPai(string caminho)
    {
        var partes = Partes(caminho);
        if (partes.Length == 0) return (null, "");
        var pai = Buscar("/" + string.Join("/", partes[..^1]));
        return (pai != null && pai.EhDiretorio ? pai : null, partes[^1]);
    }

    private int AlocarBlocos(int n)
    {
        int seguidos = 0;
        for (int i = 0; i < usado.Length; i++)
        {
            seguidos = usado[i] ? 0 : seguidos + 1;
            if (seguidos == n)
            {
                int inicio = i - n + 1;
                for (int j = inicio; j <= i; j++) usado[j] = true;
                return inicio;
            }
        }
        return -1;
    }

    public (bool ok, string msg) CriarDiretorio(string caminho)
    {
        var (pai, nome) = BuscarPai(caminho);
        if (pai == null) return (false, "diretório pai não existe");
        if (pai.Filhos.ContainsKey(nome)) return (false, "já existe");
        pai.Filhos[nome] = new Fcb { Nome = nome, EhDiretorio = true };
        return (true, "");
    }

    public (bool ok, string msg) CriarArquivo(string caminho, int blocos)
    {
        var (pai, nome) = BuscarPai(caminho);
        if (pai == null) return (false, "diretório pai não existe");
        if (pai.Filhos.ContainsKey(nome)) return (false, "já existe");
        int inicio = AlocarBlocos(blocos);
        if (inicio < 0) return (false, "sem espaço contíguo no disco");
        pai.Filhos[nome] = new Fcb { Nome = nome, Inicio = inicio, Blocos = blocos };
        return (true, $"blocos {inicio}..{inicio + blocos - 1}");
    }

    public (bool ok, string msg) Abrir(Pcb p, string caminho)
    {
        var f = Buscar(caminho);
        if (f == null) return (false, "não encontrado");
        if (f.EhDiretorio) return (false, "é um diretório");
        var entrada = new EntradaAberta { Fcb = f, Caminho = Normalizar(caminho) };
        TabelaGlobal.Add(entrada);
        int fd = p.ProximoFd++;
        p.Descritores[fd] = entrada;
        return (true, $"fd={fd}");
    }

    private KeyValuePair<int, EntradaAberta>? EntradaDoProcesso(Pcb p, string caminho)
    {
        string c = Normalizar(caminho);
        foreach (var par in p.Descritores)
            if (par.Value.Caminho == c) return par;
        return null;
    }

    public (bool ok, string msg) Fechar(Pcb p, string caminho)
    {
        var par = EntradaDoProcesso(p, caminho);
        if (par == null) return (false, "arquivo não está aberto");
        p.Descritores.Remove(par.Value.Key);
        TabelaGlobal.Remove(par.Value.Value);
        return (true, $"fd={par.Value.Key}");
    }

    /// <summary>Lê ou escreve n blocos a partir da posição atual. Não cresce o arquivo.</summary>
    public (bool ok, string msg) LerEscrever(Pcb p, string caminho, int n)
    {
        var par = EntradaDoProcesso(p, caminho);
        if (par == null) return (false, "arquivo não está aberto");
        var e = par.Value.Value;
        if (e.Posicao + n > e.Fcb.Blocos) return (false, "além do fim do arquivo");
        e.Posicao += n;
        return (true, $"posição {e.Posicao}/{e.Fcb.Blocos}");
    }

    public (bool ok, string msg) Remover(string caminho)
    {
        var f = Buscar(caminho);
        var (pai, nome) = BuscarPai(caminho);
        if (f == null || pai == null) return (false, "não encontrado");
        if (TabelaGlobal.Any(e => e.Fcb == f)) return (false, "arquivo está aberto");
        if (f.EhDiretorio && f.Filhos.Count > 0) return (false, "diretório não está vazio");
        pai.Filhos.Remove(nome);
        if (!f.EhDiretorio)
            for (int i = f.Inicio; i < f.Inicio + f.Blocos; i++) usado[i] = false;
        return (true, "");
    }

    public (bool ok, string msg) Listar(string caminho)
    {
        var f = Buscar(caminho);
        if (f == null) return (false, "não encontrado");
        if (!f.EhDiretorio) return (true, $"{f.Nome} ({f.Blocos} blocos)");
        var itens = f.Filhos.Values.OrderBy(x => x.Nome, StringComparer.Ordinal)
            .Select(x => x.EhDiretorio ? x.Nome + "/" : x.Nome);
        return (true, "[" + string.Join(", ", itens) + "]");
    }
}
