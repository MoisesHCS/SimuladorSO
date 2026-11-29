namespace SimuladorSO;

/// <summary>
/// Lê a carga de trabalho de um arquivo texto. Formato (uma instrução por linha,
/// '#' começa um comentário):
///
///   processo P1 0 2        id, instante de chegada, prioridade
///   thread                 começa uma thread do processo
///   cpu 5                  surto de CPU de 5 unidades
///   mem 2048               acesso ao endereço lógico 2048
///   es disco 3             E/S bloqueante: 3 unidades no dispositivo
///   esn terminal 2         E/S não bloqueante
///   arq criar /a.txt 4     operação de arquivo (mkdir, criar, abrir, fechar,
///                          remover, listar, ler, escrever)
///   fim                    termina o processo
/// </summary>
public static class Carga
{
    private static readonly Dictionary<string, int> ArgsArq = new()
    {
        ["mkdir"] = 1, ["criar"] = 2, ["abrir"] = 1, ["fechar"] = 1,
        ["remover"] = 1, ["listar"] = 1, ["ler"] = 2, ["escrever"] = 2
    };

    public static List<Pcb> LerArquivo(string caminho) => Analisar(File.ReadAllLines(caminho));

    public static List<Pcb> Analisar(IEnumerable<string> linhas)
    {
        var processos = new List<Pcb>();
        Pcb? pcb = null;
        Tcb? tcb = null;
        int n = 0;

        foreach (var bruta in linhas)
        {
            n++;
            string linha = bruta.Split('#')[0].Trim();
            if (linha.Length == 0) continue;
            var p = linha.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            string cmd = p[0].ToLowerInvariant();

            void Erro(string msg) => throw new FormatException($"linha {n}: {msg}");
            long Numero(string s, long minimo)
            {
                if (!long.TryParse(s, out long v) || v < minimo) Erro($"número inválido '{s}'");
                return long.Parse(s);
            }

            if (cmd == "processo")
            {
                if (pcb != null) Erro("falta 'fim' do processo anterior");
                if (p.Length != 4) Erro("use: processo <id> <chegada> <prioridade>");
                if (processos.Any(x => x.Id == p[1])) Erro($"processo '{p[1]}' repetido");
                pcb = new Pcb { Id = p[1], Chegada = Numero(p[2], 0), Prioridade = (int)Numero(p[3], 0) };
                tcb = null;
                continue;
            }

            if (pcb == null) Erro("instrução fora de um processo");

            if (cmd == "thread")
            {
                tcb = new Tcb { Id = $"{pcb!.Id}.T{pcb.Threads.Count}", Processo = pcb };
                pcb.Threads.Add(tcb);
            }
            else if (cmd == "fim")
            {
                if (pcb!.Threads.Count == 0) Erro("processo sem threads");
                processos.Add(pcb);
                pcb = null;
                tcb = null;
            }
            else
            {
                if (tcb == null) Erro("operação antes de 'thread'");
                var op = new Operacao();
                switch (cmd)
                {
                    case "cpu":
                        if (p.Length != 2) Erro("use: cpu <duração>");
                        op.Tipo = TipoOp.Cpu;
                        op.Valor = op.Restante = Numero(p[1], 1);
                        break;
                    case "mem":
                        if (p.Length != 2) Erro("use: mem <endereço>");
                        op.Tipo = TipoOp.Mem;
                        op.Valor = Numero(p[1], 0);
                        break;
                    case "es":
                    case "esn":
                        if (p.Length != 3) Erro($"use: {cmd} <dispositivo> <unidades>");
                        op.Tipo = cmd == "es" ? TipoOp.Es : TipoOp.EsNaoBloq;
                        op.Alvo = p[1].ToLowerInvariant();
                        op.Valor = Numero(p[2], 1);
                        break;
                    case "arq":
                        if (p.Length < 2 || !ArgsArq.TryGetValue(p[1].ToLowerInvariant(), out int esperados) || p.Length != 2 + esperados)
                            Erro("operação de arquivo inválida");
                        op.Tipo = TipoOp.Arq;
                        op.Alvo = p[1].ToLowerInvariant();
                        op.Args = p[2..];
                        if (op.Args.Length == 2) Numero(op.Args[1], 1);   // blocos / quantidade
                        break;
                    default:
                        Erro($"instrução desconhecida '{p[0]}'");
                        break;
                }
                tcb!.Operacoes.Add(op);
            }
        }

        if (pcb != null) throw new FormatException("o último processo não termina com 'fim'");
        return processos;
    }
}
