namespace SimuladorSO;

public enum Estado { Novo, Pronta, Executando, Bloqueada, Finalizada }

public enum TipoOp { Cpu, Mem, Es, EsNaoBloq, Arq }

/// <summary>Um passo do programa de uma thread (vem do arquivo de carga).</summary>
public class Operacao
{
    public TipoOp Tipo;
    public long Valor;               // CPU: duração; MEM: endereço; ES: unidades
    public long Restante;            // CPU: quanto ainda falta executar
    public string Alvo = "";         // ES: nome do dispositivo; ARQ: comando
    public string[] Args = Array.Empty<string>();
}

/// <summary>Bloco de controle de processo.</summary>
public class Pcb
{
    public string Id = "";
    public int Prioridade;           // menor número = maior prioridade
    public long Chegada;
    public Estado Estado = Estado.Novo;
    public long ContadorPrograma;    // quantas operações o processo já concluiu
    public long[] Registradores = new long[4];
    public List<Tcb> Threads = new();

    // espaço de endereçamento: página -> moldura (só páginas presentes)
    public Dictionary<long, int> TabelaPaginas = new();

    // arquivos abertos: descritor -> entrada da tabela global
    public Dictionary<int, EntradaAberta> Descritores = new();
    public int ProximoFd = 3;
}

/// <summary>Bloco de controle de thread. É a thread que disputa a CPU.</summary>
public class Tcb
{
    public string Id = "";
    public Pcb Processo = null!;
    public Estado Estado = Estado.Novo;
    public List<Operacao> Operacoes = new();
    public int Indice;                          // operação atual (contador de programa lógico)
    public long[] Registradores = new long[4];
    public Stack<long> Pilha = new();

    public long QuantumRestante;
    public bool RetomandoAposFalta;             // a próxima tentativa de acesso é a repetição após falta

    // dados para as métricas
    public long UltimaEntradaPronta;
    public long TempoPronta;                    // tempo total esperando na fila de prontos
    public long? PrimeiroDespacho;
    public long? Fim;
    public long TempoCpu;

    public Operacao? OpAtual => Indice < Operacoes.Count ? Operacoes[Indice] : null;
}
