namespace SimuladorSO;

public enum TipoDispositivo { Bloco, Caractere }

public class Requisicao
{
    public Tcb Thread = null!;
    public long Duracao;
    public bool Bloqueante;
}

/// <summary>Dispositivo de E/S com fila própria, atendida na ordem de chegada (FCFS).</summary>
public class Dispositivo
{
    public string Nome = "";
    public TipoDispositivo Tipo;
    public long TempoPorUnidade;
    public Queue<Requisicao> Fila = new();
    public Requisicao? Atual;                   // requisição em atendimento (null = ocioso)
    public long TempoOcupado;
    public int Atendidas;
}
