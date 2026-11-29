namespace SimuladorSO;

/// <summary>Os três experimentos do relatório. Cada um roda várias simulações e imprime uma tabela.</summary>
public static class Experimentos
{
    public static string Executar(int numero, Config baseCfg) => numero switch
    {
        1 => ComparaEscalonadores(baseCfg),
        2 => VariaQuantum(baseCfg),
        3 => VariaMolduras(baseCfg),
        _ => throw new ArgumentException("Experimento deve ser 1, 2 ou 3.")
    };

    private static Resumo Rodar(Config cfg) => Metricas.Calcular(Util.Simular(cfg));

    private static string ComparaEscalonadores(Config baseCfg)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Experimento 1: FCFS x Round Robin (quantum {baseCfg.Quantum}) x Prioridades (troca de contexto = {baseCfg.CustoTroca})");
        sb.AppendLine($"{"Carga",-12}{"Escalonador",-13}{"Retorno",9}{"Espera",9}{"Resposta",10}{"CPU %",8}{"Trocas",8}{"Tempo",8}");
        foreach (var carga in new[] { "cpu_bound", "io_bound", "mista" })
            foreach (var esc in new[] { "fcfs", "rr", "prio" })
            {
                var cfg = baseCfg.Copia();
                cfg.Carga = $"cargas/{carga}.txt";
                cfg.Escalonador = esc;
                var r = Rodar(cfg);
                sb.AppendLine($"{carga,-12}{esc,-13}{r.MediaRetorno,9:F2}{r.MediaEspera,9:F2}{r.MediaResposta,10:F2}{r.UtilCpu * 100,8:F1}{r.Trocas,8}{r.TempoTotal,8}");
            }
        return sb.ToString();
    }

    private static string VariaQuantum(Config baseCfg)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Experimento 2: Round Robin com quantum variável (carga mista, troca de contexto = {baseCfg.CustoTroca})");
        sb.AppendLine($"{"Quantum",-9}{"Retorno",9}{"Espera",9}{"Resposta",10}{"CPU %",8}{"Trocas",8}{"Tempo",8}");
        foreach (long q in new long[] { 1, 2, 4, 8, 16, 32 })
        {
            var cfg = baseCfg.Copia();
            cfg.Carga = "cargas/mista.txt";
            cfg.Escalonador = "rr";
            cfg.Quantum = q;
            var r = Rodar(cfg);
            sb.AppendLine($"{q,-9}{r.MediaRetorno,9:F2}{r.MediaEspera,9:F2}{r.MediaResposta,10:F2}{r.UtilCpu * 100,8:F1}{r.Trocas,8}{r.TempoTotal,8}");
        }
        return sb.ToString();
    }

    private static string VariaMolduras(Config baseCfg)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Experimento 3: memória com FIFO e número de molduras variável (página de {baseCfg.TamPagina}, falta = {baseCfg.TempoFalta} un.)");
        sb.AppendLine($"{"Molduras",-10}{"Acertos",9}{"Faltas",8}{"Substit.",10}{"Retorno",9}{"Tempo",8}");
        foreach (int m in new[] { 2, 3, 4, 5, 6, 8 })
        {
            var cfg = baseCfg.Copia();
            cfg.Carga = "cargas/memoria.txt";
            cfg.Escalonador = "rr";
            cfg.Molduras = m;
            var r = Rodar(cfg);
            sb.AppendLine($"{m,-10}{r.Acertos,9}{r.Faltas,8}{r.Substituicoes,10}{r.MediaRetorno,9:F2}{r.TempoTotal,8}");
        }
        return sb.ToString();
    }
}
