namespace SimuladorSO;

/// <summary>Números principais de uma execução (usado nos experimentos e nos testes).</summary>
public class Resumo
{
    public long TempoTotal;
    public double MediaRetorno, MediaEspera, MediaResposta;
    public double UtilCpu, Throughput;
    public int Trocas, Faltas, Acertos, Substituicoes;
}

public static class Metricas
{
    public static Resumo Calcular(Simulador s)
    {
        var threads = s.Processos.SelectMany(p => p.Threads).Where(t => t.Fim != null).ToList();
        var r = new Resumo
        {
            TempoTotal = s.Agora,
            Trocas = s.Trocas,
            Faltas = s.Mem.Faltas,
            Acertos = s.Mem.Acertos,
            Substituicoes = s.Mem.Substituicoes,
        };
        if (threads.Count > 0)
        {
            r.MediaRetorno = threads.Average(t => (double)(t.Fim!.Value - t.Processo.Chegada));
            r.MediaEspera = threads.Average(t => (double)t.TempoPronta);
            r.MediaResposta = threads.Average(t => (double)(t.PrimeiroDespacho!.Value - t.Processo.Chegada));
        }
        if (s.Agora > 0)
        {
            r.UtilCpu = (double)s.TempoCpu / s.Agora;
            r.Throughput = (double)s.ProcessosFinalizados / s.Agora;
        }
        return r;
    }

    public static string Relatorio(Simulador s)
    {
        var r = Calcular(s);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("=== Métricas por thread ===");
        sb.AppendLine($"{"Thread",-8}{"Chegada",8}{"Fim",8}{"Retorno",9}{"Espera",8}{"Resposta",10}{"CPU",6}");
        foreach (var t in s.Processos.SelectMany(p => p.Threads))
        {
            if (t.Fim == null) { sb.AppendLine($"{t.Id,-8} (não terminou)"); continue; }
            long chegada = t.Processo.Chegada;
            sb.AppendLine($"{t.Id,-8}{chegada,8}{t.Fim,8}{t.Fim - chegada,9}{t.TempoPronta,8}{t.PrimeiroDespacho - chegada,10}{t.TempoCpu,6}");
        }
        sb.AppendLine();
        sb.AppendLine("=== Métricas gerais ===");
        sb.AppendLine($"Escalonador: {s.Esc.Nome}");
        sb.AppendLine($"Tempo total: {r.TempoTotal}");
        sb.AppendLine($"Retorno médio: {r.MediaRetorno:F2}   Espera média: {r.MediaEspera:F2}   Resposta média: {r.MediaResposta:F2}");
        sb.AppendLine($"Utilização da CPU: {r.UtilCpu:P1}   Tempo em trocas de contexto: {s.TempoTroca}");
        sb.AppendLine($"Throughput: {r.Throughput:F4} processos/unidade ({s.ProcessosFinalizados} processos)");
        sb.AppendLine($"Trocas de contexto: {r.Trocas}");
        sb.AppendLine($"Memória: {r.Acertos} acertos, {r.Faltas} faltas de página, {r.Substituicoes} substituições");
        foreach (var d in s.Dispositivos.Values)
            sb.AppendLine($"Dispositivo {d.Nome} ({d.Tipo}): utilização {(s.Agora > 0 ? (double)d.TempoOcupado / s.Agora : 0):P1}, {d.Atendidas} requisições");
        return sb.ToString();
    }
}
