using SimuladorSO;

const string Ajuda = """
    Uso: SimuladorSO [opções]

      --carga <arquivo>       arquivo da carga de trabalho (padrão: cargas/mista.txt)
      --escalonador <nome>    fcfs | rr | prio (padrão: fcfs)
      --quantum <n>           quantum do Round Robin (padrão: 4)
      --troca <n>             custo da troca de contexto (padrão: 1)
      --pagina <n>            tamanho da página (padrão: 1024)
      --molduras <n>          número de molduras de memória (padrão: 4)
      --tempo-falta <n>       tempo para atender uma falta de página (padrão: 5)
      --disco <n>             tempo por unidade de E/S do disco (padrão: 2)
      --terminal <n>          tempo por unidade de E/S do terminal (padrão: 1)
      --semente <n>           semente registrada no log (padrão: 42)
      --log <arquivo>         grava o log completo em arquivo
      --silencioso            não imprime o log na tela, só as métricas
      --experimento <1|2|3>   roda um dos experimentos do relatório
      --ajuda                 mostra esta mensagem

    Exemplo: SimuladorSO --carga cargas/mista.txt --escalonador rr --quantum 3
    """;

try
{
    var cfg = new Config();
    for (int i = 0; i < args.Length; i++)
    {
        string Valor() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"falta o valor de {args[i]}");
        long Numero() => long.TryParse(Valor(), out long v) && v >= 0 ? v : throw new ArgumentException($"valor inválido para {args[i - 1]}");

        switch (args[i])
        {
            case "--carga": cfg.Carga = Valor(); break;
            case "--escalonador": cfg.Escalonador = Valor().ToLowerInvariant(); break;
            case "--quantum": cfg.Quantum = Numero(); break;
            case "--troca": cfg.CustoTroca = Numero(); break;
            case "--pagina": cfg.TamPagina = Numero(); break;
            case "--molduras": cfg.Molduras = (int)Numero(); break;
            case "--tempo-falta": cfg.TempoFalta = Numero(); break;
            case "--disco": cfg.TempoDisco = Numero(); break;
            case "--terminal": cfg.TempoTerminal = Numero(); break;
            case "--semente": cfg.Semente = (int)Numero(); break;
            case "--log": cfg.ArquivoLog = Valor(); break;
            case "--silencioso": cfg.Silencioso = true; break;
            case "--experimento": cfg.Experimento = (int)Numero(); break;
            case "--ajuda": Console.WriteLine(Ajuda); return 0;
            default: throw new ArgumentException($"opção desconhecida: {args[i]}");
        }
    }

    if (cfg.Experimento != null)
    {
        Console.WriteLine(Experimentos.Executar(cfg.Experimento.Value, cfg));
        return 0;
    }

    var sim = Util.Simular(cfg, cfg.Silencioso ? null : Console.WriteLine);
    if (!cfg.Silencioso) Console.WriteLine();
    Console.WriteLine(Metricas.Relatorio(sim));
    if (cfg.ArquivoLog != null) File.WriteAllLines(cfg.ArquivoLog, sim.Log);
    return 0;
}
catch (Exception ex) when (ex is ArgumentException or FormatException or FileNotFoundException)
{
    Console.Error.WriteLine($"Erro: {ex.Message}");
    Console.Error.WriteLine("Use --ajuda para ver as opções.");
    return 1;
}
catch (Exception ex)
{
    // qualquer outro erro: mostra tudo para facilitar o diagnóstico
    Console.Error.WriteLine($"Erro inesperado: {ex}");
    return 2;
}
