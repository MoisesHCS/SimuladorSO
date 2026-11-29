# SimuladorSO

Simulador didático de sistema operacional, orientado a eventos discretos, feito em C# (.NET 8).
Simula processos e threads, escalonamento de CPU, memória paginada, entrada e saída e um
sistema de arquivos. O tempo é um **relógio lógico**: ele só avança de um evento para o próximo,
nunca usa o relógio real da máquina.

## Integrantes

- Moisés Henrique Campanholo da Silva — RA: 114518
- Felipe Apolinário de Souza — RA: 114771
- Bruno Otavio Passini — RA: 115660
- João Victor Marquesan — RA: 114610
- Anderson Pantolfi Moraes — RA: 114426
- Gabriel Vinícius Krebski — RA: 115442

## Ferramentas de apoio utilizadas

> **Preencher antes da entrega.** A seção 15 da especificação exige que o grupo informe os
> materiais e ferramentas de apoio usados, conforme as orientações da disciplina. Descrevam aqui,
> com honestidade, o que foi usado (por exemplo, assistentes de IA) e para quê.

## Como compilar e executar

Requisito: .NET SDK 8.0. O projeto não usa nenhuma biblioteca externa.

```
dotnet build
dotnet run --project src/SimuladorSO -- --carga cargas/mista.txt --escalonador rr --quantum 3
```

No Visual Studio, abra `SimuladorSO.sln`, deixe `SimuladorSO` como projeto de inicialização e
aperte F5. Sem argumentos ele roda a carga `cargas/mista.txt` com FCFS.

### Parâmetros

| Opção | Significado | Padrão |
|---|---|---|
| `--carga <arquivo>` | arquivo da carga de trabalho | `cargas/mista.txt` |
| `--escalonador <fcfs\|rr\|prio>` | política de escalonamento | `fcfs` |
| `--quantum <n>` | quantum do Round Robin | 4 |
| `--troca <n>` | custo da troca de contexto | 1 |
| `--pagina <n>` | tamanho da página | 1024 |
| `--molduras <n>` | número de molduras de memória | 4 |
| `--tempo-falta <n>` | tempo para atender uma falta de página | 5 |
| `--disco <n>` / `--terminal <n>` | tempo por unidade de E/S de cada dispositivo | 2 / 1 |
| `--semente <n>` | semente registrada no log (as cargas atuais não usam aleatoriedade) | 42 |
| `--log <arquivo>` | grava o log completo em arquivo | — |
| `--silencioso` | só imprime as métricas, sem o log na tela | — |
| `--experimento <1\|2\|3>` | roda um dos experimentos do relatório | — |

Parâmetros inválidos, carga inexistente ou mal formada geram uma mensagem de erro e código de
saída 1, sem imprimir resultados parciais.

### Testes

```
dotnet run --project tests/SimuladorSO.Testes
```

Os testes não usam biblioteca externa (um pequeno verificador próprio), então rodam offline.
Cobrem: ordem da fila de eventos, transições de estado, FCFS, Round Robin (quantum), prioridades,
custo de troca de contexto, métricas, tradução de endereço, falta de página com FIFO,
bloqueio/desbloqueio por falta e por E/S, fila FCFS do dispositivo, E/S não bloqueante,
operações de arquivo, leitura de carga inválida, determinismo e a execução de todas as cargas
com os três escalonadores.

## Formato da carga de trabalho

Arquivo texto, uma instrução por linha, `#` começa um comentário:

```
processo P1 0 2        # id, instante de chegada, prioridade
thread                 # começa uma thread do processo
cpu 5                  # surto de CPU de 5 unidades
mem 2048               # acesso ao endereço lógico 2048
es disco 3             # E/S bloqueante: 3 unidades no dispositivo "disco"
esn terminal 2         # E/S não bloqueante (a thread continua executando)
arq criar /a.txt 4     # operação de arquivo (veja abaixo)
fim                    # fim do processo
```

Operações de arquivo (`arq <comando> ...`): `mkdir <caminho>`, `criar <caminho> <blocos>`,
`abrir <caminho>`, `fechar <caminho>`, `remover <caminho>`, `listar <caminho>`,
`ler <caminho> <blocos>`, `escrever <caminho> <blocos>`.

Cargas em `cargas/`: `cpu_bound.txt`, `io_bound.txt`, `mista.txt` (as três pedidas),
`memoria.txt` (sequência de páginas do experimento 3), `arquivos.txt` (todas as operações de
arquivo, inclusive erros) e `verificacao.txt` (pequena, para conferir à mão).

## Arquitetura

| Arquivo | O que tem |
|---|---|
| `Evento.cs` | `Evento` e `FilaDeEventos` (ordenada por tempo e, no empate, pela ordem de agendamento) |
| `Processos.cs` | `Pcb`, `Tcb`, `Operacao` e o enum `Estado` |
| `Escalonadores.cs` | interface `IEscalonador` e as três políticas |
| `Memoria.cs` | paginação, molduras e substituição FIFO |
| `Dispositivos.cs` | `Dispositivo` (fila própria) e `Requisicao` |
| `SistemaArquivos.cs` | árvore de diretórios, `Fcb`, tabela global de arquivos abertos |
| `Simulador.cs` | o núcleo: relógio, laço de eventos, despacho, bloqueio e desbloqueio |
| `Carga.cs` | leitura do arquivo de carga |
| `Metricas.cs` | cálculo e impressão das métricas |
| `Experimentos.cs` | os três experimentos |
| `Config.cs`, `Program.cs`, `Util.cs` | parâmetros e linha de comando |

**Como o simulador funciona.** O `Simulador` tira da fila o evento de menor tempo, avança o relógio
até ele e trata o evento. Os tipos de evento são: chegada de processo, fim de troca de contexto,
fim de uma fatia de CPU, fim de uma operação de E/S e fim do atendimento de uma falta de página.
Depois de tratar todos os eventos de um mesmo instante, se a CPU estiver livre, o escalonador
escolhe a próxima thread. Uma thread executa suas operações em sequência: operações instantâneas
(acesso à memória com acerto, arquivos) são feitas na hora; um surto de CPU agenda o seu fim; E/S
bloqueante ou falta de página tiram a thread da CPU e a colocam em `Bloqueada` até o evento que a
libera. Toda mudança de estado de thread e de processo é escrita no log com o instante.

**Determinismo.** Não há aleatoriedade. Eventos no mesmo instante saem na ordem em que foram
agendados, e os empates nas políticas são resolvidos pela ordem de entrada na fila de prontos.
A mesma carga e os mesmos parâmetros geram sempre o mesmo log.

## Decisões de projeto

- **FCFS:** fila simples, sem preempção.
- **Round Robin:** quantum configurável; ao estourar, a thread volta ao fim da fila.
- **Prioridades: não preemptivo.** Menor número = maior prioridade; empate pela ordem de entrada na
  fila de prontos. Uma thread de prioridade maior que chega espera a CPU ser liberada.
- **Troca de contexto:** o custo é cobrado quando a CPU passa para uma thread diferente da última
  que a usou. Durante a troca a CPU não executa nenhuma thread. O tempo é contabilizado à parte.
- **Memória:** paginação com tabela de páginas por processo (as threads de um processo
  compartilham a tabela) e substituição **global FIFO**. Um acesso com acerto não consome tempo.
  Uma falta bloqueia a thread por `--tempo-falta` unidades; ao final a página é carregada e o
  acesso é repetido. A repetição não é contada como acerto. (First fit e best fit não se aplicam
  à paginação.)
- **E/S:** dois dispositivos, `disco` (bloco) e `terminal` (caractere), cada um com fila FCFS.
  O tempo de serviço é `unidades × tempo por unidade` do dispositivo. Na E/S bloqueante a thread
  sai da CPU; na não bloqueante ela continua e não há espera ativa em nenhum caso.
- **Arquivos:** alocação **contígua** (first fit) em um disco de blocos. É simples e a leitura é
  rápida, mas o tamanho do arquivo é fixo na criação (não há como crescer) e o disco pode se
  fragmentar. `ler` e `escrever` avançam a posição do descritor e também geram uma E/S
  bloqueante no disco. Cada processo tem sua tabela de descritores; existe uma tabela global de
  arquivos abertos.
- **Métricas por thread:** retorno = fim − chegada do processo; espera = tempo total na fila de
  prontos; resposta = primeiro despacho − chegada. A utilização da CPU conta só o tempo executando
  threads (a troca de contexto aparece separada).

## Experimentos

Resultados em `experimentos/` (reproduzir com `--experimento 1`, `2` ou `3`).

1. **FCFS × Round Robin × Prioridades** nas três cargas (`experimento1.txt`).
2. **Quantum** de 1 a 32 na carga mista (`experimento2.txt`).
3. **Memória:** número de molduras de 2 a 8 com FIFO (`experimento3.txt`).

## Limitações

- Prioridades não preemptivo e sem envelhecimento (pode haver espera longa para prioridade baixa).
- Substituição só FIFO (LRU e Clock não foram implementados).
- Arquivos de tamanho fixo e alocação contígua; não há permissões nem hierarquia de usuários.
- Só dois dispositivos, ambos com política FCFS (sem SSTF/SCAN).
- Acesso à memória com acerto não consome tempo.
- A semente é aceita e registrada, mas as cargas não usam aleatoriedade.
