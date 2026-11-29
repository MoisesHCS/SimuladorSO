namespace SimuladorSO;

/// <summary>Parâmetros da simulação (valores padrão; a linha de comando sobrescreve).</summary>
public class Config
{
    public string Carga = "cargas/mista.txt";    //--carga <arquivo>
    public string Escalonador = "fcfs";          // fcfs | rr | prio --escalonador <nome>
    public long Quantum = 4;                    //--quantum <n>
    public long CustoTroca = 1;                  // custo de trocar a thread na CPU --troca <n>
    public long TamPagina = 1024;               //--pagina <n>
    public int Molduras = 4;                    //--molduras <n>
    public long TempoFalta = 5;                  // tempo para atender uma falta de página --tempo-falta <n>
    public long TempoDisco = 2;                  // por unidade de E/S --disco <n>
    public long TempoTerminal = 1;               // por unidade de E/S --terminal <n>
    public int BlocosDisco = 256;
    public int Semente = 42;                     // reservada: as cargas não usam aleatoriedade
    public string? ArquivoLog;                  //--log <arquivo>
    public bool Silencioso;                      // não imprime o log na tela
    public int? Experimento;                   //--experimento <1|2|3>   --ajuda

    public Config Copia() => (Config)MemberwiseClone();
}
