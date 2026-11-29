namespace SimuladorSO;

/// <summary>
/// Núcleo da simulação. Mantém o relógio lógico e a fila de eventos: o tempo só
/// avança de um evento para o próximo. A política de escalonamento vem de fora
/// (IEscalonador); aqui ficam o despacho, o bloqueio/desbloqueio e a integração
/// com memória, dispositivos e arquivos.
/// </summary>
public class Simulador
{
    public readonly Config Cfg;
    public readonly IEscalonador Esc;
    public readonly Memoria Mem;
    public readonly SistemaArquivos Arquivos;
    public readonly Dictionary<string, Dispositivo> Dispositivos = new();
    public readonly List<Pcb> Processos;
    public readonly List<string> Log = new();
    public Action<string>? AoRegistrar;          // chamado a cada linha de log

    public long Agora;                           // relógio lógico
    public long TempoCpu;                        // tempo da CPU executando threads
    public long TempoTroca;                      // tempo gasto em trocas de contexto
    public int Trocas;
    public int ProcessosFinalizados;

    private readonly FilaDeEventos eventos = new();
    private bool cpuOcupada;
    private Tcb? ultima;                         // última thread que usou a CPU

    public Simulador(Config cfg, List<Pcb> processos)
    {
        Cfg = cfg;
        Processos = processos;
        Esc = Escalonadores.Criar(cfg.Escalonador, cfg.Quantum);
        Mem = new Memoria(cfg.TamPagina, cfg.Molduras);
        Arquivos = new SistemaArquivos(cfg.BlocosDisco);
        Dispositivos["disco"] = new Dispositivo { Nome = "disco", Tipo = TipoDispositivo.Bloco, TempoPorUnidade = cfg.TempoDisco };
        Dispositivos["terminal"] = new Dispositivo { Nome = "terminal", Tipo = TipoDispositivo.Caractere, TempoPorUnidade = cfg.TempoTerminal };
    }

    private void Registrar(string msg)
    {
        string linha = $"[t={Agora}] {msg}";
        Log.Add(linha);
        AoRegistrar?.Invoke(linha);
    }

    // ---------------------------------------------------------------- laço principal

    public void Executar()
    {
        Registrar($"início: carga={Cfg.Carga} escalonador={Esc.Nome} troca={Cfg.CustoTroca} " +
                  $"página={Cfg.TamPagina} molduras={Cfg.Molduras} semente={Cfg.Semente}");
        foreach (var p in Processos)
            eventos.Agendar(new Evento { Tempo = p.Chegada, Tipo = TipoEvento.Chegada, Processo = p });

        while (!eventos.Vazia)
        {
            var e = eventos.Retirar();
            Agora = e.Tempo;
            Tratar(e);
            // só escolhe a próxima thread depois de tratar todos os eventos do mesmo instante
            if (eventos.Vazia || eventos.ProximoTempo != Agora) Despachar();
        }
        Registrar("fim da simulação");
    }

    private void Tratar(Evento e)
    {
        switch (e.Tipo)
        {
            //coloca as threads do processo na fila de prontas
            //um processo chegou ao sistema
            case TipoEvento.Chegada:
                foreach (var t in e.Processo!.Threads)
                    TornarPronta(t, "chegada");
                break;

            //a troca acabou, então a thread começa a rodar (Rodar)
            //terminou a troca de contexto, a thread já pode rodar
            case TipoEvento.FimTroca:
                Rodar(e.Thread!);
                break;

            //o pedaço de CPU acabou, então chama FimDeFatia
            //a thread terminou um pedaço de uso da CPU
            case TipoEvento.FimFatia:
                FimDeFatia(e.Thread!, e.Valor);
                break;

            //libera o dispositivo, desbloqueia a thread e atende o próximo da fila
            //o disco ou terminal terminou o pedido
            case TipoEvento.FimEs:
                var d = e.Dispositivo!;
                d.TempoOcupado += e.Requisicao!.Duracao;
                d.Atendidas++;
                d.Atual = null;
                Registrar($"{d.Nome}: E/S de {e.Requisicao.Thread.Id} concluída");
                if (e.Requisicao.Bloqueante)
                    TornarPronta(e.Requisicao.Thread, $"E/S em {d.Nome} concluída");
                IniciarServico(d);
                break;

            //carrega a página na memória e a thread volta a ficar pronta
            //terminou de carregar a página que faltava
            case TipoEvento.FimFalta:
                var t2 = e.Thread!;
                Mem.Carregar(t2.Processo, e.Valor, out string? vitima);
                Registrar($"{t2.Id}: página {e.Valor} carregada" + (vitima != null ? $" (substituiu {vitima})" : ""));
                t2.RetomandoAposFalta = true;
                TornarPronta(t2, "falta de página atendida");
                break;
        }
    }

    // ---------------------------------------------------------------- estados

    private void MudarEstado(Tcb t, Estado novo, string motivo)
    {
        Registrar($"{t.Id}: {t.Estado} -> {novo} ({motivo})");
        t.Estado = novo;

        var p = t.Processo;
        var estadoProc =
            p.Threads.All(x => x.Estado == Estado.Finalizada) ? Estado.Finalizada :
            p.Threads.Any(x => x.Estado == Estado.Executando) ? Estado.Executando :
            p.Threads.Any(x => x.Estado == Estado.Pronta) ? Estado.Pronta :
            p.Threads.Any(x => x.Estado == Estado.Bloqueada) ? Estado.Bloqueada : Estado.Novo;
        if (estadoProc != p.Estado)
        {
            Registrar($"{p.Id}: processo {p.Estado} -> {estadoProc}");
            p.Estado = estadoProc;
        }
    }

    private void TornarPronta(Tcb t, string motivo)
    {
        MudarEstado(t, Estado.Pronta, motivo);
        t.UltimaEntradaPronta = Agora;
        Esc.Adicionar(t);
    }

    private void Avancar(Tcb t)
    {
        t.Indice++;
        t.Processo.ContadorPrograma++;
    }

    // ---------------------------------------------------------------- CPU

    /// <summary>Se a CPU está livre, escolhe a próxima thread pronta e a despacha.</summary>
    private void Despachar()
    {
        while (!cpuOcupada)
        {
            var t = Esc.Proximo();
            if (t == null) return;

            cpuOcupada = true;
            t.TempoPronta += Agora - t.UltimaEntradaPronta;
            t.PrimeiroDespacho ??= Agora;
            t.QuantumRestante = Esc.Quantum;
            MudarEstado(t, Estado.Executando, "despacho");

            bool troca = ultima != null && ultima != t;
            ultima = t;
            if (troca)
            {
                Trocas++;
                if (Cfg.CustoTroca > 0)
                {
                    TempoTroca += Cfg.CustoTroca;
                    Registrar($"troca de contexto para {t.Id} (custo {Cfg.CustoTroca})");
                    eventos.Agendar(new Evento { Tempo = Agora + Cfg.CustoTroca, Tipo = TipoEvento.FimTroca, Thread = t });
                    return;
                }
            }
            // se a thread sair da CPU na hora (bloqueou ou terminou), o laço escolhe outra
            Rodar(t);
        }
    }

    /// <summary>
    /// Executa a thread a partir da operação atual. Operações instantâneas são
    /// feitas direto; um surto de CPU agenda o seu fim; bloqueio ou término
    /// libera a CPU.
    /// </summary>
    private void Rodar(Tcb t)
    {
        while (true)
        {
            var op = t.OpAtual;
            if (op == null) { Finalizar(t); return; }

            if (op.Tipo == TipoOp.Cpu)
            {
                long fatia = op.Restante;
                if (Esc.Quantum > 0) fatia = Math.Min(fatia, t.QuantumRestante);
                eventos.Agendar(new Evento { Tempo = Agora + fatia, Tipo = TipoEvento.FimFatia, Thread = t, Valor = fatia });
                return;
            }

            switch (op.Tipo)
            {
                case TipoOp.Mem:
                    if (!AcessarMemoria(t, op)) return;      // falta de página: thread bloqueou
                    break;
                case TipoOp.Es:
                    SolicitarEs(t, op.Alvo, op.Valor, true);
                    break;
                case TipoOp.EsNaoBloq:
                    SolicitarEs(t, op.Alvo, op.Valor, false);
                    break;
                case TipoOp.Arq:
                    ExecutarArquivo(t, op);
                    break;
            }
            Avancar(t);
            if (t.Estado != Estado.Executando) return;       // bloqueou em E/S
        }
    }

    private void FimDeFatia(Tcb t, long fatia)
    {
        var op = t.OpAtual!;
        op.Restante -= fatia;
        TempoCpu += fatia;
        t.TempoCpu += fatia;
        if (Esc.Quantum > 0) t.QuantumRestante -= fatia;
        if (op.Restante == 0) Avancar(t);

        if (t.OpAtual == null)
            Finalizar(t);
        else if (Esc.Quantum > 0 && t.QuantumRestante == 0)
        {
            cpuOcupada = false;
            TornarPronta(t, "quantum expirou");
        }
        else
            Rodar(t);
    }

    private void Finalizar(Tcb t)
    {
        cpuOcupada = false;
        t.Fim = Agora;
        MudarEstado(t, Estado.Finalizada, "fim do programa");
        if (t.Processo.Estado == Estado.Finalizada)
        {
            ProcessosFinalizados++;
            Mem.Liberar(t.Processo);
            Registrar($"{t.Processo.Id}: processo finalizado, memória liberada");
        }
    }

    // ---------------------------------------------------------------- memória

    /// <summary>Devolve false se houve falta de página (a thread fica bloqueada).</summary>
    private bool AcessarMemoria(Tcb t, Operacao op)
    {
        var p = t.Processo;
        long pagina = Mem.Pagina(op.Valor);
        long desl = Mem.Deslocamento(op.Valor);

        if (p.TabelaPaginas.TryGetValue(pagina, out int moldura))
        {
            // a repetição de um acesso que já deu falta não conta como acerto
            if (t.RetomandoAposFalta) t.RetomandoAposFalta = false;
            else Mem.Acertos++;
            t.Registradores[0] = op.Valor;
            Registrar($"{t.Id}: acesso {op.Valor} -> página {pagina}, deslocamento {desl}, moldura {moldura}");
            return true;
        }

        Mem.Faltas++;
        Registrar($"{t.Id}: acesso {op.Valor} -> FALTA DE PÁGINA (página {pagina})");
        cpuOcupada = false;
        MudarEstado(t, Estado.Bloqueada, $"falta de página {pagina}");
        eventos.Agendar(new Evento { Tempo = Agora + Cfg.TempoFalta, Tipo = TipoEvento.FimFalta, Thread = t, Valor = pagina });
        return false;
    }

    // ---------------------------------------------------------------- E/S

    private void SolicitarEs(Tcb t, string nome, long unidades, bool bloqueante)
    {
        if (!Dispositivos.TryGetValue(nome, out var d))
        {
            Registrar($"{t.Id}: dispositivo '{nome}' não existe, operação ignorada");
            return;
        }
        var req = new Requisicao { Thread = t, Duracao = unidades * d.TempoPorUnidade, Bloqueante = bloqueante };
        Registrar($"{t.Id}: E/S em {d.Nome} ({unidades} un., {(bloqueante ? "bloqueante" : "não bloqueante")})");
        if (bloqueante)
        {
            cpuOcupada = false;
            MudarEstado(t, Estado.Bloqueada, $"E/S em {d.Nome}");
        }
        d.Fila.Enqueue(req);
        IniciarServico(d);
    }

    private void IniciarServico(Dispositivo d)
    {
        if (d.Atual != null || d.Fila.Count == 0) return;
        d.Atual = d.Fila.Dequeue();
        Registrar($"{d.Nome}: atendendo {d.Atual.Thread.Id} (duração {d.Atual.Duracao})");
        eventos.Agendar(new Evento { Tempo = Agora + d.Atual.Duracao, Tipo = TipoEvento.FimEs, Dispositivo = d, Requisicao = d.Atual });
    }

    // ---------------------------------------------------------------- arquivos

    private void ExecutarArquivo(Tcb t, Operacao op)
    {
        var p = t.Processo;
        var a = op.Args;
        (bool ok, string msg) r = op.Alvo switch
        {
            "mkdir" => Arquivos.CriarDiretorio(a[0]),
            "criar" => Arquivos.CriarArquivo(a[0], int.Parse(a[1])),
            "abrir" => Arquivos.Abrir(p, a[0]),
            "fechar" => Arquivos.Fechar(p, a[0]),
            "remover" => Arquivos.Remover(a[0]),
            "listar" => Arquivos.Listar(a[0]),
            _ => Arquivos.LerEscrever(p, a[0], int.Parse(a[1]))      // ler / escrever
        };
        Registrar($"{t.Id}: arq {op.Alvo} {string.Join(' ', a)} -> {(r.ok ? "ok" : "ERRO")} {r.msg}".TrimEnd());

        // ler e escrever também ocupam o disco (bloqueante)
        if (r.ok && (op.Alvo == "ler" || op.Alvo == "escrever"))
            SolicitarEs(t, "disco", int.Parse(a[1]), true);
    }
}
