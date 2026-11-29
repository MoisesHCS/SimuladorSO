namespace SimuladorSO.Testes;

using static Teste;

public static class Testes
{
    public static void FilaDeEventos_OrdenaPorTempoEDesempataPorSequencia()
    {
        var fila = new FilaDeEventos();
        fila.Agendar(new Evento { Tempo = 5, Valor = 1 });
        fila.Agendar(new Evento { Tempo = 2, Valor = 2 });
        fila.Agendar(new Evento { Tempo = 5, Valor = 3 });
        Igual(2L, fila.Retirar().Valor, "primeiro (menor tempo)");
        Igual(1L, fila.Retirar().Valor, "empate: o agendado antes sai antes");
        Igual(3L, fila.Retirar().Valor, "último");
        Verdadeiro(fila.Vazia, "fila vazia");
    }

    public static void Estados_TransicoesDeUmaThreadSaoRegistradas()
    {
        var sim = Rodar("processo A 0 1\nthread\ncpu 3\nfim\n");
        Igual(Estado.Finalizada, Thread(sim, "A.T0").Estado, "estado final da thread");
        Igual(Estado.Finalizada, sim.Processos[0].Estado, "estado final do processo");
        Verdadeiro(sim.Log.Any(l => l.Contains("A.T0: Novo -> Pronta")), "Novo -> Pronta");
        Verdadeiro(sim.Log.Any(l => l.Contains("A.T0: Pronta -> Executando")), "Pronta -> Executando");
        Verdadeiro(sim.Log.Any(l => l.Contains("A.T0: Executando -> Finalizada")), "Executando -> Finalizada");
    }

    public static void Fcfs_AtendeNaOrdemDeChegada()
    {
        var sim = Rodar("processo A 0 1\nthread\ncpu 4\nfim\nprocesso B 1 1\nthread\ncpu 2\nfim\n");
        Igual(4L, Thread(sim, "A.T0").Fim!.Value, "fim de A");
        Igual(6L, Thread(sim, "B.T0").Fim!.Value, "fim de B");
    }

    public static void RoundRobin_RevezaPeloQuantum()
    {
        var sim = Rodar("processo A 0 1\nthread\ncpu 6\nfim\nprocesso B 0 1\nthread\ncpu 6\nfim\n",
                        c => { c.Escalonador = "rr"; c.Quantum = 2; });
        // A 0-2, B 2-4, A 4-6, B 6-8, A 8-10, B 10-12
        Igual(10L, Thread(sim, "A.T0").Fim!.Value, "fim de A");
        Igual(12L, Thread(sim, "B.T0").Fim!.Value, "fim de B");
        Igual(5, sim.Trocas, "trocas de contexto");
    }

    public static void Prioridade_EscolheMenorNumeroEDesempataPorOrdem()
    {
        var sim = Rodar("processo A 0 5\nthread\ncpu 4\nfim\n" +
                        "processo B 1 3\nthread\ncpu 2\nfim\n" +
                        "processo C 1 1\nthread\ncpu 2\nfim\n" +
                        "processo D 1 1\nthread\ncpu 2\nfim\n",
                        c => c.Escalonador = "prio");
        // A executa até 4 (sem preempção); depois C (prio 1), D (prio 1, chegou depois) e B (prio 3)
        Igual(4L, Thread(sim, "A.T0").Fim!.Value, "fim de A");
        Igual(6L, Thread(sim, "C.T0").Fim!.Value, "fim de C");
        Igual(8L, Thread(sim, "D.T0").Fim!.Value, "fim de D");
        Igual(10L, Thread(sim, "B.T0").Fim!.Value, "fim de B");
    }

    public static void TrocaDeContexto_CustoEhContabilizado()
    {
        var sim = Rodar("processo A 0 1\nthread\ncpu 2\nfim\nprocesso B 0 1\nthread\ncpu 2\nfim\n", c => c.CustoTroca = 3);
        // A 0-2; troca 2-5; B 5-7
        Igual(1, sim.Trocas, "trocas");
        Igual(3L, sim.TempoTroca, "tempo em troca");
        Igual(7L, Thread(sim, "B.T0").Fim!.Value, "fim de B");
    }

    public static void Metricas_RetornoEsperaERespostaDeUmaCargaPequena()
    {
        var sim = Rodar("processo A 0 1\nthread\ncpu 4\nfim\nprocesso B 1 1\nthread\ncpu 2\nfim\n");
        var b = Thread(sim, "B.T0");
        Igual(5L, b.Fim!.Value - 1, "retorno de B");
        Igual(3L, b.TempoPronta, "espera de B");
        Igual(3L, b.PrimeiroDespacho!.Value - 1, "resposta de B");
        var r = Metricas.Calcular(sim);
        Igual(1.0, r.UtilCpu, "CPU sempre ocupada");
        Igual(2.0 / 6, r.Throughput, "throughput");
    }

    public static void Memoria_TraducaoDeEndereco()
    {
        var mem = new Memoria(100, 2);
        Igual(2L, mem.Pagina(250), "página");
        Igual(50L, mem.Deslocamento(250), "deslocamento");
    }

    public static void Memoria_FaltaDePaginaEFifo()
    {
        // páginas 0,1,0,2,1 com 2 molduras: faltas em 0,1,2 (2 tira a 0, a mais antiga); acertos em 0 e 1
        var sim = Rodar("processo A 0 1\nthread\nmem 0\nmem 100\nmem 0\nmem 200\nmem 100\nfim\n",
                        c => { c.TamPagina = 100; c.Molduras = 2; c.TempoFalta = 5; });
        Igual(3, sim.Mem.Faltas, "faltas");
        Igual(2, sim.Mem.Acertos, "acertos");
        Igual(1, sim.Mem.Substituicoes, "substituições");
        Verdadeiro(sim.Log.Any(l => l.Contains("substituiu A página 0")), "vítima FIFO é a página 0");
        Igual(15L, Thread(sim, "A.T0").Fim!.Value, "3 faltas x 5 unidades");
    }

    public static void Memoria_FaltaBloqueiaEDesbloqueiaAThread()
    {
        var sim = Rodar("processo A 0 1\nthread\nmem 0\nfim\nprocesso B 0 1\nthread\ncpu 3\nfim\n", c => c.TempoFalta = 5);
        Verdadeiro(sim.Log.Any(l => l.Contains("A.T0: Executando -> Bloqueada")), "bloqueou na falta");
        Verdadeiro(sim.Log.Any(l => l.Contains("A.T0: Bloqueada -> Pronta")), "desbloqueou depois de atendida");
        Igual(3L, Thread(sim, "B.T0").Fim!.Value, "B usa a CPU enquanto A espera");
    }

    public static void ES_BloqueiaEDesbloqueiaEOutraThreadUsaACpu()
    {
        // disco: 3 unidades x 2 = 6 de tempo de serviço
        var sim = Rodar("processo A 0 1\nthread\ncpu 2\nes disco 3\ncpu 1\nfim\nprocesso B 0 1\nthread\ncpu 4\nfim\n");
        Verdadeiro(sim.Log.Any(l => l.Contains("A.T0: Executando -> Bloqueada")), "bloqueou na E/S");
        Verdadeiro(sim.Log.Any(l => l.Contains("A.T0: Bloqueada -> Pronta")), "desbloqueou");
        Igual(6L, Thread(sim, "B.T0").Fim!.Value, "B executa de 2 a 6 enquanto A espera o disco");
        Igual(9L, Thread(sim, "A.T0").Fim!.Value, "A volta em 8 e termina em 9");
    }

    public static void ES_FilaDoDispositivoEhFcfs()
    {
        var sim = Rodar("processo A 0 1\nthread\nes disco 2\nfim\nprocesso B 0 1\nthread\nes disco 2\nfim\n");
        Igual(4L, Thread(sim, "A.T0").Fim!.Value, "A é atendido primeiro (2 x 2)");
        Igual(8L, Thread(sim, "B.T0").Fim!.Value, "B espera A no disco");
    }

    public static void ES_NaoBloqueanteNaoTiraAThreadDaCpu()
    {
        var sim = Rodar("processo A 0 1\nthread\nesn terminal 5\ncpu 2\nfim\n");
        Verdadeiro(!sim.Log.Any(l => l.Contains("A.T0: Executando -> Bloqueada")), "não bloqueou");
        Igual(2L, Thread(sim, "A.T0").Fim!.Value, "terminou sem esperar o terminal");
    }

    public static void Arquivos_OperacoesBasicas()
    {
        var fs = new SistemaArquivos(16);
        var p = new Pcb { Id = "P" };
        Verdadeiro(fs.CriarDiretorio("/d").ok, "mkdir");
        Verdadeiro(!fs.CriarDiretorio("/d").ok, "mkdir repetido falha");
        Verdadeiro(fs.CriarArquivo("/d/a", 4).ok, "criar");
        Verdadeiro(!fs.CriarArquivo("/x/a", 1).ok, "criar em diretório inexistente falha");
        Verdadeiro(!fs.CriarArquivo("/d/grande", 100).ok, "sem espaço no disco");
        Verdadeiro(fs.Abrir(p, "/d/a").ok, "abrir");
        Igual(1, fs.TabelaGlobal.Count, "tabela global");
        Verdadeiro(fs.LerEscrever(p, "/d/a", 3).ok, "ler 3 de 4 blocos");
        Verdadeiro(!fs.LerEscrever(p, "/d/a", 2).ok, "ler além do fim falha");
        Verdadeiro(!fs.Remover("/d/a").ok, "não remove arquivo aberto");
        Verdadeiro(fs.Fechar(p, "/d/a").ok, "fechar");
        Igual(0, fs.TabelaGlobal.Count, "tabela global vazia");
        Igual("[a]", fs.Listar("/d").msg, "listar");
        Verdadeiro(fs.Remover("/d/a").ok, "remover");
        Igual("[]", fs.Listar("/d").msg, "listar vazio");
    }

    public static void Arquivos_BlocosLiberadosPodemSerReusados()
    {
        var fs = new SistemaArquivos(4);
        Verdadeiro(fs.CriarArquivo("/a", 4).ok, "ocupa o disco todo");
        Verdadeiro(!fs.CriarArquivo("/b", 1).ok, "disco cheio");
        fs.Remover("/a");
        Verdadeiro(fs.CriarArquivo("/b", 4).ok, "depois de remover, há espaço de novo");
    }

    public static void Carga_ArquivoInvalidoDaErroComALinha()
    {
        var ex = Assert_Lanca(() => Carga.Analisar(new[] { "processo A 0 1", "thread", "cpu abc", "fim" }));
        Verdadeiro(ex != null && ex.Message.Contains("linha 3"), "mensagem cita a linha");
    }

    public static void Determinismo_MesmaEntradaGeraOMesmoLog()
    {
        var a = Rodar(File.ReadAllText(Util.Localizar("cargas/mista.txt")!), c => { c.Escalonador = "rr"; c.CustoTroca = 1; });
        var b = Rodar(File.ReadAllText(Util.Localizar("cargas/mista.txt")!), c => { c.Escalonador = "rr"; c.CustoTroca = 1; });
        Verdadeiro(a.Log.SequenceEqual(b.Log), "logs iguais");
    }

    public static void TodasAsCargasTerminam()
    {
        foreach (var nome in new[] { "cpu_bound", "io_bound", "mista", "memoria", "arquivos", "verificacao" })
            foreach (var esc in new[] { "fcfs", "rr", "prio" })
            {
                var sim = Rodar(File.ReadAllText(Util.Localizar($"cargas/{nome}.txt")!), c => { c.Escalonador = esc; c.CustoTroca = 1; });
                Verdadeiro(sim.Processos.All(p => p.Estado == Estado.Finalizada), $"{nome}/{esc}: todos finalizados");
            }
    }

    private static Exception? Assert_Lanca(Action acao)
    {
        try { acao(); return null; } catch (Exception e) { return e; }
    }
}
