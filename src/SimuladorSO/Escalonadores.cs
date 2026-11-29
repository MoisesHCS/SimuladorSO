namespace SimuladorSO;

public interface IEscalonador
{
    string Nome { get; }
    long Quantum { get; }            // 0 = a thread só sai da CPU ao bloquear ou terminar
    bool Vazio { get; }
    void Adicionar(Tcb t);
    Tcb? Proximo();
}

/// <summary>Primeiro a entrar na fila de prontos, primeiro a executar.</summary>
public class EscalonadorFcfs : IEscalonador
{
    private readonly Queue<Tcb> fila = new();
    public string Nome => "FCFS";
    public long Quantum => 0;
    public bool Vazio => fila.Count == 0;
    public void Adicionar(Tcb t) => fila.Enqueue(t);
    public Tcb? Proximo() => fila.Count > 0 ? fila.Dequeue() : null;
}

/// <summary>Fila circular com quantum fixo. Quem estoura o quantum volta ao fim da fila.</summary>
public class EscalonadorRoundRobin : IEscalonador
{
    private readonly Queue<Tcb> fila = new();
    public EscalonadorRoundRobin(long quantum)
    {
        if (quantum <= 0) throw new ArgumentException("O quantum deve ser positivo.");
        Quantum = quantum;
    }
    public string Nome => $"Round Robin (quantum {Quantum})";
    public long Quantum { get; }
    public bool Vazio => fila.Count == 0;
    public void Adicionar(Tcb t) => fila.Enqueue(t);
    public Tcb? Proximo() => fila.Count > 0 ? fila.Dequeue() : null;
}

/// <summary>
/// Prioridades, NÃO preemptivo: uma thread que chega com prioridade maior espera
/// a CPU ser liberada. Menor número = maior prioridade. Empate: quem entrou
/// primeiro na fila de prontos.
/// </summary>
public class EscalonadorPrioridade : IEscalonador
{
    private readonly List<(Tcb thread, long ordem)> fila = new();
    private long contador;
    public string Nome => "Prioridades (não preemptivo)";
    public long Quantum => 0;
    public bool Vazio => fila.Count == 0;
    public void Adicionar(Tcb t) => fila.Add((t, contador++));

    public Tcb? Proximo()
    {
        if (fila.Count == 0) return null;
        var melhor = fila[0];
        foreach (var item in fila)
        {
            if (item.thread.Processo.Prioridade < melhor.thread.Processo.Prioridade ||
                (item.thread.Processo.Prioridade == melhor.thread.Processo.Prioridade && item.ordem < melhor.ordem))
                melhor = item;
        }
        fila.Remove(melhor);
        return melhor.thread;
    }
}

public static class Escalonadores
{
    public static IEscalonador Criar(string nome, long quantum) => nome switch
    {
        "fcfs" => new EscalonadorFcfs(),
        "rr" => new EscalonadorRoundRobin(quantum),
        "prio" => new EscalonadorPrioridade(),
        _ => throw new ArgumentException($"Escalonador desconhecido: '{nome}' (use fcfs, rr ou prio).")
    };
}
