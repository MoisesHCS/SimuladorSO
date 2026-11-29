namespace SimuladorSO;

public class Moldura
{
    public Pcb? Dono;                // null = moldura livre
    public long Pagina;
}

/// <summary>
/// Memória paginada. Páginas e molduras têm o mesmo tamanho. A substituição é
/// global e FIFO: sai a página que está há mais tempo carregada.
/// </summary>
public class Memoria
{
    private readonly Moldura[] molduras;
    private Queue<int> ordemDeCarga = new();    // índices das molduras, da mais antiga para a mais nova

    public long TamPagina { get; }
    public int Acertos, Faltas, Substituicoes;

    public Memoria(long tamPagina, int numMolduras)
    {
        if (tamPagina <= 0 || numMolduras <= 0) throw new ArgumentException("Tamanho da página e número de molduras devem ser positivos.");
        TamPagina = tamPagina;
        molduras = new Moldura[numMolduras];
        for (int i = 0; i < numMolduras; i++) molduras[i] = new Moldura();
    }

    public long Pagina(long endereco) => endereco / TamPagina;
    public long Deslocamento(long endereco) => endereco % TamPagina;

    /// <summary>Coloca a página em uma moldura livre ou, se não houver, no lugar da mais antiga.</summary>
    public int Carregar(Pcb p, long pagina, out string? vitima)
    {
        vitima = null;
        if (p.TabelaPaginas.TryGetValue(pagina, out int jaCarregada)) return jaCarregada;   // outra thread já trouxe
        int f = Array.FindIndex(molduras, m => m.Dono == null);
        if (f < 0)
        {
            f = ordemDeCarga.Dequeue();
            var v = molduras[f];
            v.Dono!.TabelaPaginas.Remove(v.Pagina);
            vitima = $"{v.Dono.Id} página {v.Pagina}";
            Substituicoes++;
        }
        molduras[f].Dono = p;
        molduras[f].Pagina = pagina;
        p.TabelaPaginas[pagina] = f;
        ordemDeCarga.Enqueue(f);
        return f;
    }

    /// <summary>Libera todas as molduras de um processo que terminou.</summary>
    public void Liberar(Pcb p)
    {
        foreach (var m in molduras)
            if (m.Dono == p) m.Dono = null;
        p.TabelaPaginas.Clear();
        ordemDeCarga = new Queue<int>(ordemDeCarga.Where(i => molduras[i].Dono != null));
    }
}
