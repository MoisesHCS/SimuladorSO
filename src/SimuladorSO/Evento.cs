namespace SimuladorSO;

public enum TipoEvento { Chegada, FimTroca, FimFatia, FimEs, FimFalta }

/// <summary>Algo que acontece em um instante do relógio lógico.</summary>
public class Evento
{
    public long Tempo;
    public long Seq;                 // desempate: ordem em que foi agendado
    public TipoEvento Tipo;
    public Pcb? Processo;
    public Tcb? Thread;
    public Dispositivo? Dispositivo;
    public Requisicao? Requisicao;
    public long Valor;               // FimFatia: tamanho da fatia; FimFalta: página
}

/// <summary>
/// Fila de eventos futuros, ordenada por (tempo, seq). Com o seq, dois eventos
/// no mesmo instante sempre saem na ordem em que foram agendados.
/// </summary>
public class FilaDeEventos
{
    private readonly PriorityQueue<Evento, (long, long)> fila = new();
    private long proxima;

    public bool Vazia => fila.Count == 0;
    public long ProximoTempo => fila.Peek().Tempo;

    public void Agendar(Evento e)
    {
        e.Seq = proxima++;
        fila.Enqueue(e, (e.Tempo, e.Seq));
    }

    public Evento Retirar() => fila.Dequeue();
}
