namespace SimuladorSO.Testes;

/// <summary>Verificações mínimas, sem biblioteca externa: cada teste é um método que usa Igual/Verdadeiro.</summary>
public static class Teste
{
    public static int Verificacoes, Falhas;
    public static string Atual = "";

    public static void Igual<T>(T esperado, T obtido, string o_que)
    {
        Verificacoes++;
        if (!EqualityComparer<T>.Default.Equals(esperado, obtido))
        {
            Falhas++;
            Console.WriteLine($"  FALHOU [{Atual}] {o_que}: esperado {esperado}, obtido {obtido}");
        }
    }

    public static void Verdadeiro(bool condicao, string o_que) => Igual(true, condicao, o_que);

    public static Simulador Rodar(string carga, Action<Config>? ajusta = null)
    {
        var cfg = new Config { CustoTroca = 0 };
        ajusta?.Invoke(cfg);
        var sim = new Simulador(cfg, Carga.Analisar(carga.Split('\n')));
        sim.Executar();
        return sim;
    }

    public static Tcb Thread(Simulador s, string id) => s.Processos.SelectMany(p => p.Threads).First(t => t.Id == id);
}
