# Ideias e pendências

Cada linha guarda o estado atual. Antes de propor algo, procure aqui.

## Agora: acertar a série 30

| O quê | Estado |
|---|---|
| Programar em pasta nem sempre termina | Até a 1.5.0, trabalho comprido podia gravar `(já gravado)` dentro de um arquivo, e o modelo mudava o código sem poder conferir. Na 1.6.0, prova difícil de C# (23 testes, 10 minutos, raciocínio médio): 4 de 5 rodadas com 23 de 23, em 2 a 3 minutos. A que falhou (13 de 23) repetiu cinco vezes o mesmo erro de chave sobrando; por isso a conferência passou a mostrar o código em volta do erro (ainda não medido) |
| RTX 30 com 10 GB ou mais | O ajuste automático (64K, q8) não foi medido numa placa dessas. "Copiar diagnóstico" traz os números |
| Linux | Sem teste numa placa de verdade, nem da atualização com um clique |

## Próximas melhorias do aplicativo

| O quê | Por quê |
|---|---|
| Não desistir quando a resposta fica comprida demais | Um pedido grande ("faça o programa completo") parou em 88 s sem gravar nada: pedir ao modelo um arquivo por vez e seguir |
| Entender a ferramenta escrita como texto | No mesmo caso ele escreveu `{"name":"escrever",...}` na resposta em vez de chamar a ferramenta |
| Dividir pedido grande em etapas | **Feito (1.8.0):** o modelo planeja, faz uma etapa por conversa, confere, anota e revê o pedido no fim; `continue` retoma. Provado com modelo simulado; falta medir com o de verdade |
| Rodar o programa, não só compilar | **Feito na 1.7.0; só .NET, com a opção Abrir ligada.** Abre uma cópia, mede os controles de cada tela e manda as fotos ao modelo quando o pedido mexeu em tela; roda um teste curto escrito por ele numa pasta à parte |
| Caderno de lições com pesos (ideia do usuário, 2027-01-01) | **Feito na 1.7.0.** Uma regra por erro consertado; o peso sobe quando o erro volta ou a lição ajuda e desce quando não ajuda. Falta medir o ganho |
| O mesmo para outras linguagens (pedido do usuário, 2027-01-01: conversar depois) | **Parte feita (1.8.0):** reconhece 12 linguagens, sugere o comando, avisa o que falta instalar e guarda lições de cada uma. Provado com o compilador do Java e o Python; as outras só no reconhecimento (não estão neste PC). Teste de uso e consulta às bibliotecas ainda são só do .NET |
| Limite de passos | **Feito na 1.7.0:** de 60 para 120 idas, com lembrete de conferir a cada 8 mudanças |
| Pesquisar o erro na internet antes de pedir ajuda (ideia do usuário, 2027-01-01) | **Feito na 1.7.0.** No segundo erro igual, pergunta; só lê a lista de sites confiáveis, que a pessoa muda no menu do estado. Erro de .NET vai à busca oficial da Microsoft (`learn.microsoft.com/api/mcp`, sem chave, 0,6 s); o resto, ao DuckDuckGo, que recusa depois de umas sete pesquisas seguidas. Google descartado: a API de busca fechou para clientes novos e acaba em 2027-01-01 |
| Procurar o nome certo nas bibliotecas do PC | **Feito na 1.7.0.** Depois de cada conferência que falha, 0,2 s. Num projeto de teste achou `Color`, `SelectionMode`, `Multiline`, `ToInt32` e os do `DataGridView`; fica de fora o nome que falta dentro da própria classe (`BackgroundColor` numa tela). Falta medir o ganho |
| Mais ferramentas para compensar o tamanho do modelo (pedido do usuário, 2027-01-01) | **Feitos na 1.7.0:** trocar em todos os arquivos de uma vez; a linha do código junto de cada erro; aviso quando ele relê sem mudar nada (o aplicativo apagava as leituras antigas e ele recomeçava a ler tudo). Também: cada arquivo é conferido ao ser gravado, antes que o engano seja copiado para os outros, e o erro traz a troca pronta. Consulta de um tipo do .NET antes de usar (`ver_tipo`) e mapa do projeto com classes e métodos. Faltam, na ordem: etapas com lista de tarefas; rodar o programa e ver o erro |
| Modo autônomo (ideia do usuário, 2027-01-01) | Um pedido grande vai até o fim sem perguntas: divide em etapas, faz, compila, abre, usa as telas, revê o pedido item por item e conserta. Só consultar outra IA pede autorização. Etapas, revisão final, uso das telas e limite de 1 hora e meia feitos, a publicar. Falta medir |
| Lista de conferência e revisor separado (pesquisa de 2027-01-01) | **Feito (1.8.0)** (provado com modelo simulado; falta medir com o de verdade). Tirar do pedido uma lista de itens que podem ser testados, todos "faltando"; o plano diz o que fazer, não como programar; cada item só fica pronto com prova (compilou, abriu, testou); no fim, um revisor em conversa nova, que não viu o trabalho, procura o que falta. Base: anthropic.com/engineering (effective-harnesses-for-long-running-agents e harness-design-long-running-apps), arXiv 2310.01798 e 2504.16563 |
| Recusar item que junta várias coisas | **Feito (1.8.0).** No primeiro plano de verdade (2027-01-01), a lista saiu com 5 itens, um por tela, e o revisor não tem como conferir campo por campo. O aplicativo devolve o item comprido ou com várias partes para ser separado |
| Páginas da web | **Feito (1.8.0).** Navegador escondido, medida em 1280 e 390 px, erros de JavaScript e de rede, roteiro e fotos. Provado com páginas de arquivos, ASP.NET, Python e Node. Faltam os projetos que se montam antes (Vite, Next, Angular), no Linux e com o modelo de verdade |
| Usar as telas como uma pessoa | **Feito (1.8.0); só Windows Forms.** Um roteiro (clicar, escrever, escolher, responder, ver) numa cópia com dados vazios; recusa campo coberto, desligado ou fora da tela. Provado cadastrando, editando e eliminando num programa pronto; falta ver o modelo escrever o roteiro. Preencher os campos, clicar em guardar, fechar, reabrir e ver se ficou gravado. O teste de uso de hoje só chama as classes |
| Ponto de volta por etapa | **Feito (1.8.0).** Depois de duas tentativas, a terceira recomeça de como a etapa começou. Guardar a pasta quando a etapa passa; se a seguinte piorar e não se acertar, voltar àquele ponto em vez de remendar |
| Projeto inicial pronto | Começar de um esqueleto que já compila e abre (menu, telas, banco), para o modelo só preencher |
| Conjunto de provas do aplicativo | 3 ou 4 exercícios diferentes, rodados a cada versão, para saber se uma mudança melhorou mesmo ou foi sorte |
| Layout automático nas telas (sugestão do Antigravity, 2027-01-01) | **Feito (1.8.0).** Modelos prontos de menu, cadastro e lista, em Windows Forms e em página da web. Falta medir com o modelo de verdade |
| Travar quando ele gira (Antigravity) | **Feito (1.8.0).** Aviso a cada 10 passos sem mudar arquivo; com 16, ler e testar são recusados; com 24, para |
| Entregar as assinaturas das classes com o pedido de teste (Antigravity) | **Feito (1.8.0).** E de novo quando o teste não compila |
| `--no-restore` quando o `.csproj` não mudou (Antigravity) | Medir antes: a conferência leva uns 3 s |
| Sintaxe com Roslyn antes de gravar (Antigravity) | Ganho pequeno: a compilação já devolve o erro em 3 s, e seria mais um pacote no aplicativo |
| Foto só quando a medida acusar defeito (Antigravity) | **Não fazer:** a foto achou um menu vazio que a medida não acusou |
| Reaproveitar o que já foi lido (Antigravity) | **Já existe:** 95% reaproveitado em 117 chamadas; leitura 103 s, escrita 603 s (67 mil tokens). O tempo está em quanto ele escreve, não no que lê |
| Campo sem rótulo vira defeito | **Feito (1.12.0).** Nas páginas (rótulo, texto ao lado ou exemplo) e nas janelas do Windows (cada texto serve a um campo só). Achou os rótulos trocados da prova 16; nas janelas, com texto de exemplo no projeto, só acusa listas |
| Defeitos achados pelo Gemini Neon (2027-01-01), conferidos no código | **Feito (1.8.0):** original perdido quando o mesmo arquivo vem com maiúsculas diferentes; "12.50" virava 1250 no roteiro; `ver_tipo` falhava em lista de valores grande; atalhos de arquivo para fora da pasta eram lidos |
| Outras sugestões do Gemini Neon para o aplicativo | **Feito (1.8.0):** uma gravação da configuração por vez; tipo do projeto lido dos arquivos (valia só até 120); outra página não mostra nem consulta o aplicativo; motor, testes e navegador fecham junto com ele no Windows; `trocar` aceita a margem errada quando há um lugar só e diz as linhas quando há vários; erro que só mudou de linha conta como o mesmo; leitura da placa com prazo. Sem chave por abertura: outro programa do próprio computador ainda alcança o servidor |
| Editar o código dentro do aplicativo | **Feito (1.8.0):** editor com cores, salvar sem passar por cima do que mudou no disco, pedir mudança num trecho, aviso ao modelo e abrir no VS Code (este sem teste) |
| Orientar sem parar o trabalho | **Feito (1.8.0):** entra no próximo passo e vale para as etapas seguintes e o revisor |
| Mostrar o plano antes de começar (opcional) | **Feito (1.8.0):** nas opções da pasta; a pessoa corrige itens e etapas |
| Comentar uma linha das mudanças | **Feito (1.8.0)** |
| Apontar na foto da tela | **Feito (1.8.0):** com o nome do controle, em Windows Forms e em páginas |
| Regras da pasta | **Feito (1.8.0):** `NEUTRINO.md`, ou o `AGENTS.md` que já existir |
| Fila de pedidos | **Feito (1.8.0):** para depois de um erro; some se o aplicativo fechar |
| Relatório do pedido | **Feito (1.8.0):** no fim da resposta: itens, arquivos, conferência, teste, telas, tempo e fotos |
| Git da pasta | **Feito (1.8.0):** grava cada etapa pronta, só os arquivos que o modelo mudou, sem rodar ganchos |
| Roteiro que dava certo por engano | **Corrigido (1.8.0).** Se o programa se fechava no meio do roteiro, o resultado era ok. Agora é falha, e "fechar" não encerra a primeira tela quando a outra já se fechou sozinha |
| Formato de número do Python em C# | **Feito (1.8.0).** `{valor:.2}` compila e mostra 150 como "1502"; a conferência acusa |
| Tabela em que não se escolhe a linha | **Feito (1.8.0).** `DataGridView` sem `FullRowSelect` e sem cabeçalho de linhas: o clique escolhe só a célula. A conferência acusa, e o roteiro das telas não marca mais a linha à força |
| Controle meio escondido | **Feito (1.8.0).** A medida das telas acusa a tabela ou o quadro com um lado atrás de outro controle (ordem errada do `Dock`) |
| Rodar programa de console | **Feito (1.8.0); só .NET.** `rodar`: argumentos, arquivos, respostas digitadas, saída e código esperados. Os casos certos rodam de novo quando o código muda. Provado com modelo simulado |
| Lembrar de `decimal` em nota e dinheiro | **Feito (1.8.0).** Regra para .NET e aviso ao gravar nota ou dinheiro em `double` |
| Mesma letra no Windows e no Linux | **Feito (1.8.0).** Hanken Grotesk nos botões e Source Serif 4 nas respostas, embutidas (licença OFL) |
| Total de tokens por pedido (pedido do usuário, 2027-01-01) | **Feito (1.8.0).** Embaixo da resposta. Uma ida interrompida no meio não entra, porque o motor só conta no fim |
| Círculo do contexto e botão Compactar (pedido do usuário, 2027-01-01) | **Feito (1.8.0).** Provado com modelo simulado; com o de verdade, o resumo guardou os dados da conversa |
| Proteção contra calor igual à do BNT (pedido do usuário, 2027-01-01) | **Feito (1.8.0).** 87 °C por 30 s para, 78 °C volta. Provado com motor de mentira no Windows; falta com o de verdade e no Linux. No motor da Fermion, que trabalha num programa filho, só o próximo pedido espera |
| Configurações com tamanho da tela e uma chave por recurso (pedido do usuário, 2027-01-01) | **Feito (1.8.0).** Falta ver o tamanho da tela no Linux |
| Motor: kernels largos logo depois do reaproveitamento (Gemini, conferido no código) | `next_chunk` alinha em 16 e o primeiro pedaço fica com 497 a 511 tokens, mas `wide_blackwell` só aceita 512 ou 576 em diante (limites escolhidos para a 5070 Ti). **Medido na 3060 (2027-01-01)**, limites em 192, nas duas ordens, resultado idêntico: o bloco de 448 lê cerca de 10% mais rápido; os de 192 e 320, 2%, dentro do ruído (até 5%). São uns 0,04 s por ida ao modelo: pequeno, está no motor 1.1.0 |
| Motor: leitura Q4 com `mma.sync` (Gemini, conferido) | **Feito (1.12.0) do motor.** Medido na 3060 (2027-01-01): só 1% a 1,5% mais rápida, resultado idêntico |
| Motor: verificação da cópia em Q4 (Gemini, conferido) | **Medido (2027-01-01), sem ganho.** Um `verify_q4` empata ou fica 3% mais lento |
| Motor: escrita Q4 com busca antecipada (Gemini, conferido) | **Feito (1.12.0) do motor.** Medido na 3060 (2027-01-01), resposta idêntica: 9% mais rápida em conversa curta, 13% a 16% com 6 mil tokens, 31% ou mais com 24 mil |
| Motor: ideias do QServe (github.com/mit-han-lab/qserve) | **Estudado (2027-01-01), nada a trazer.** Feito para servidor com muitos pedidos juntos, sem medida com um só; a maior técnica dele na atenção em 4 bits, a busca antecipada, já está no motor |
| Modo silencioso (pedido do usuário, 2027-01-01) | **Feito (1.12.0).** Teto de 5/7 do relógio, por um ajudante com permissão de administrador que devolve a placa ao normal quando o aplicativo fecha. Medido só na 3060 |
| Menos tensão na placa (undervolt) | **Medido na 3060 (2027-01-01), não vale.** Até +150 MHz na mesma tensão, resposta idêntica: escrita de 102,5 para 104,5 tok/s (+2%), leitura +4% a 5%. Travada em 1500 MHz, gasta 87 W em vez de 129 e escreve 12% mais devagar |
| Aviso de lista com as linhas em branco (da prova real, 2027-01-01) | **Feito (1.12.0).** O `usar_telas` diz que as colunas não estão ligadas aos dados |
| Aviso de projeto .NET que não gera programa (do conjunto de provas, 2027-01-01) | **Feito (1.12.0).** Main sem `OutputType`: compilava, nunca rodava e escondia a ferramenta `rodar` |
| `rodar` em outras linguagens (Python, JavaScript, Java...) | **Feito (1.12.0).** Rodado de verdade em C#, VB .NET, Python, JavaScript, TypeScript e Java; Go, Rust, C, C++, Ruby, PHP e Dart escritos e não rodados, por falta deles no PC |
| React montado com Vite: montar e olhar a página (pedido do usuário, 2027-01-01) | **Feito (1.12.0).** Vite e Create React App; o roteiro faz o papel do servidor de dados e nada sai para outro endereço. Provado com React 19 e Vite 8. Next e Angular, não |
| Ferramenta apagar, só do que o pedido criou, e parar a conferência repetida sem mudança (1º pedido real de API, 2027-01-01) | **Feito (1.12.0).** Um segundo `.csproj` criado por engano deixava o modelo preso |
| Revisão da 1.12.0 pelo Gemini (2027-01-01) | **Feita.** Duas rodadas, 19 pontos na primeira: nomes de arquivo na linha de comando, `ver_comando` fora da pasta, fim de linha de .bat e .sh, trava do banco, API sem compilar e outros corrigidos; console com o servidor desligado fica como está, de propósito |
| Provar scripts PowerShell rodando (2027-01-01) | **Feito na 1.13.0.** `rodar` serve a PowerShell, .bat e bash, isolados pelo AppContainer ou pelo bubblewrap. Limites: a pasta atual aparece como `Teste:\`, `dir` do cmd e robocopy acusam acesso negado, e serviços, WMI e rede ficam sem prova |
| Programa numa subpasta da solução (do primeiro pedido real de API, 2027-01-01) | **Feito (1.12.0).** Procura até duas pastas abaixo; entre vários, janelas, API, página e console, nessa ordem. Falta deixar escolher quando há API e página na mesma solução |
| Provar uma API sem página (pedido do usuário, 2027-01-01) | **Feito (1.12.0).** `chamar_api`: pedidos em sequência, com status e textos esperados, numa cópia com dados vazios |
| Banco num servidor: não rodar o programa (2027-01-01) | **Feito (1.12.0).** Achado ao ler o código: a cópia usaria o SQL Server de verdade. Falta deixar a pessoa indicar um banco de teste |
| Base de documentação para PowerShell, bash, bat, SQL e ASP (pedido do usuário, 2027-01-01) | **Feito (1.12.0).** `ver_guia` (guias do aplicativo), `ver_comando` (ajuda do computador) e conferência de scripts sem executar. SQL e ASP clássico só têm guia, sem conferência |
| Clicar em outros programas de janela do projeto: WPF, Avalonia, Java (pergunta do usuário, 2027-01-01) | **Pendente.** Hoje Windows Forms e web. Pela automação do Windows, só no programa do projeto, nunca nos outros abertos |
| Nome DevJR (usuário, 2027-01-02) | **Feito na 1.13.0.** Ícone escuro com as letras JR, escolhido por ele entre dez do Gemini. No lugar de Junior N. Quem tem o antigo recebe a troca pelos nomes de arquivo antigos; o repositório `junior-n` passou a `devjr` |
| Motor nas Configurações (usuário, 2027-01-02) | **Feito.** Aba Motor com a descrição de cada um, downloads e diagnóstico; o sino só mostra versões novas |
| Encerrar com um teste ainda errado (2027-01-02) | **Corrigido.** Depois de muitas rodadas ele dizia "chega" e terminava como pronto; agora repete o caso errado e manda consertar, com limite |
| Ser achado na busca (usuário, 2027-01-02) | **Feito:** tópicos e descrição em inglês no GitHub; resumo em inglês no README sobe na próxima versão. A busca do GitHub esconde cópias (fork), e o motor é uma |
| `testar` e telas em VB .NET | **Pendente.** O teste das classes e o roteiro das telas são em C#; em VB .NET só o `rodar` |
| Falta de pacote ou de programa não é erro de código (Gemini, 2027-01-01) | **Pendente.** `ModuleNotFoundError`, `Cannot find module`, porta ocupada: avisar a pessoa em vez de gastar consertos |
| "Falso verde": `TODO` deixado no código ou teste apagado para passar (Gemini, 2027-01-01) | **Pendente.** Medir nas provas antes: pode acusar quando o pedido manda mudar o teste |
| Motor: tamanhos de lançamento da 5070 Ti (Gemini) | **Medido na 3060 (2027-01-01), sem ganho.** `o_warps` 12 e 8, `GateUpTiles` 2, `MoETokens` 32 e 48, nas duas ordens: nenhum ganha dos atuais; o de 48 lê uns 5% mais devagar |
| Motor: reserva de memória do `--copy-draft` (Gemini) | **Não se reproduz (2027-01-01).** Com `--vram-cap` de 4830, 4850 e 4870 o motor passa parte da conversa para a memória do computador e sobe normalmente |
| Motor: entradas sem conferência (Gemini, conferido) | **Feito (motor 1.1.0):** temperatura fora de 0 a 2 e `top_p` fora de 0 a 1 são recusados. `max_tokens` negativo é sem limite de propósito |
| Motor: três kernels sem uso e memória de trabalho menor (Gemini) | `n2_gqa_reduce`, `n2_o_h8q3` e `n2_moe_reduce_sconv_resid_1tok` só são carregados. Os 35 a 40 MiB a menos são conta dele, não medida |
| Guardar o índice das bibliotecas e a compilação dos testes (Gemini) | Medido (2027-01-01): a consulta leva 0,1 s, não compensa; o teste leva 6,4 s, quase tudo compilação |
| Pedir ajuda a outra IA (ideia do usuário, 2027-01-01) | **Feito (1.8.0)**, pelo programa e pela chave, na aba IAs. Provado com programas e servidores de mentira; falta uma pergunta de verdade a cada uma. Escolha dele: automática, pedindo autorização. Quando trava (mesmo erro 3 vezes), o trabalho pausa e mostra o que vai sair (erro, trecho, o que já tentou); com o sim, envia, recebe a dica e continua. Desligada de início, com a chave da pessoa e limite de pedidos por trabalho. IAs: Claude, GPT e Antigravity (escolha dele). Documentação lida em 2027-01-01: `agy -p` (Antigravity) pode ser chamado por outro programa com a própria conta, sem alterar o programa (FAQ); `claude -p` aceita a assinatura do dono do PC, mas quem distribui um programa deve usar chave; `codex exec` aceita a conta ChatGPT, e a OpenAI recomenda chave para uso por programas |
| Tela em inglês e espanhol (ideia do usuário, 2027-01-01) | **Feito (1.8.0).** Aba Geral, muda na hora. Os recados que vão para o modelo seguem em português, com a ordem de falar no idioma da tela. Provado com o modelo de verdade nas duas línguas |
| Ligar ao GitHub (ideia do usuário, 2027-01-01) | **Feito (1.8.0).** Baixa um projeto, mostra o que vai sair, envia num ramo e abre o pedido de mudança no site. Provado com um GitHub de mentira; falta um envio de verdade |
| Atender o formato da Anthropic (2027-01-01) | Ideia. O motor só fala o formato da OpenAI; com o outro, o Claude Code e parecidos ligariam no Neutrino. O Maya, motor do Inkling-2-Mini, atende os dois |
| Motor: usar a memória que sobra na placa (usuário, 2027-01-01) | **Feito (1.9.0).** Memória da placa: Automático, Velocidade (64 mil tokens com o modelo auxiliar, 5.665 MB) ou Contexto (98 mil sem ele, 5.763 MB). Medido na 3060: código novo de 112 para 175 tok/s, respostas idênticas; 4 de 4 dados achados em 60 mil (lidos em 83 s) e em 93 mil tokens (136 s). Com um render 4K ao lado cai a 36 tok/s e ficaria em 47: o aplicativo percebe e abre o motor de novo na pergunta seguinte (volta a 170). Sem prova em placas de 8 GB ou mais |
| Motor: sorteio na placa com ferramentas (Gemini, conferido e medido) | **Feito (motor 1.1.0).** Pedido com ferramentas sorteava cada palavra no processador. Agora só dentro da chamada: 3% a 5% mais rápido, mesma resposta com a mesma semente |
| Tokens por segundo no monitor da placa (usuário, 2027-01-01) | **Feito (1.9.0).** O motor conta os tokens escritos em `/health`; vale também para outros programas ligados nele |
| Perguntar ao abrir se quer atualizar (usuário, 2027-01-01) | **Feito (1.9.0).** Aplicativo e motor; uma vez por versão, e se desliga nas Configurações. Provado trocando o motor 1.0.0 pelo 1.1.0 |
| Nome próprio (usuário, 2027-01-01) | **Feito (1.10.0).** Junior N, com ícone do robozinho; "Neutrino" é marca da Fermion. Quem tem a 1.9.0 recebe a troca pelos nomes de arquivo antigos, que saem junto |
| Testes de tela em segundo plano (usuário, 2027-01-01) | **Feito (1.11.0).** O programa testado abre numa área de trabalho escondida do Windows. Medido com um vigia de janelas: antes apareciam 4 e uma roubava o foco; agora nenhuma, com as mesmas fotos e respostas |
| Falsos vermelhos ao usar as telas (prova real, 2027-01-01) | **Feito (1.12.0).** "ver TEXTO" aceita o que o aviso do último passo dizia, como já era na web, e "escolher TEXTO" sem o nome da lista acha a linha |
| Apontar a chave errada (prova real, 2027-01-01) | **Feito (1.12.0).** Com uma `}` a mais o compilador acusava 9 linhas depois, e o modelo regravou 349 linhas. Agora o recuo mostra onde foi |
| Avisar que cada roteiro e cada teste começa com o banco vazio (prova real, 2027-01-01) | **Feito (1.12.0).** O modelo procurava o que tinha cadastrado em outro roteiro e ia consertar um erro que não existia. Testado no Windows; na web, falta provar |
| Botão sem Click e linha com mais valores do que colunas (prova real, 2027-01-01) | **Feito (1.12.0).** Os dois compilam e estragam o programa em silêncio. Nenhum alarme falso nas entregas antigas |
| Escolher a linha da tabela como o clique de verdade (prova real, 2027-01-01) | **Feito (1.12.0).** O programa recebia a linha anterior |
| Clicar na linha da tabela pelo texto, e aviso de colunas em dobro (prova real, 2027-01-01) | **Feito (1.12.0).** "clicar Ana" escolhe a linha quando não há botão com esse nome. Com Columns.Add e DataSource juntos, a tabela mostrava 12 colunas em vez de 6 |
| Modelo de lista sem o "1" fixo (2027-01-01) | **Feito (1.12.0).** O exemplo trazia `Rows.Add(1, "Exemplo")`, e o modelo copiou o 1 para as telas dele: todas as linhas ficavam com o código 1 |
| Modelo de tela de edição e roteiro com dois registros (Gemini, 2027-01-01) | **Não fazer** (decisão do usuário): só serviriam ao Windows Forms. O projeto inicial pronto também não. O que entra tem de servir a qualquer linguagem |
| Parar quando os passos não melhoram (Gemini, 2027-01-01) | **Feito (1.12.0).** Qualquer linguagem: no 5º conserto seguido sem passar, avisa; no 9º, a etapa recomeça de outro jeito. Nas provas antigas quem se recuperou chegou a 7. Provado num projeto Python com motor de mentira |
| Entender a ferramenta escrita como texto (2027-01-01) | **Feito (1.12.0).** Só quando a resposta termina no pedido e a ferramenta existe; exemplo no meio do texto não conta |
| Conjunto fixo de provas (2027-01-01) | **Feito**, fora do repositório: o mesmo enunciado em C#, Python, JavaScript e Java, um conserto e uma página web, com corretor e comparação com a rodada anterior |
| Modelos de tela por linguagem vindos da internet (ideia do usuário, 2027-01-01) | **Pendente, para React.** O shadcn (MIT) entrega sem chave o código de uma tela pronta em `ui.shadcn.com/r/styles/new-york-v4/NOME.json`, com os pacotes de que precisa; usa Tailwind. Só com o site entre os confiáveis. Depois de o aplicativo conseguir abrir projetos com Vite. Para programas de janela não achei nenhum |
| Desbloqueio dos núcleos de tensores por UEFI (nv-uefi-unlocker, 2027-01-01) | **Não serve.** Na RTX 3060 Laptop libera FP16/BF16 (+55% a +69%, uma medida); o motor usa os núcleos em 8 bits, que já vêm na velocidade cheia. Não há núcleos a mais na série 30 |
| Recusar regravar arquivo grande, mais etapas, trocar um método inteiro (Gemini, 2027-01-01) | Ideias, não medidas. A medida das telas (corte, sobreposição) que ele também sugere já existe |
| Parar o texto que se repete sem fim (prova real, 2027-01-01) | **Feito (1.12.0).** Quatro voltas exatas do mesmo trecho: corta, guarda o começo e manda escolher o mais simples; na terceira vez a etapa recomeça. No texto da prova, corta em 3.000 de 16.294 letras; nenhum alarme falso nos outros 143 textos |
| Falso vermelho no teste (prova real, 2027-01-01) | **Feito (1.10.0).** O SQLite segurava o banco que o teste apagava no fim. O que passa fica verde |
| Motor preso no modo simples depois de falhar uma vez ao abrir | **Feito (1.10.0).** A próxima abertura tenta de novo a memória toda |
| Motor: outras ideias do Gemini sobre os motores do Inkling-2-Mini | Não conferidas: conversas inteiras guardadas na memória do computador, leitura densa em FP16 nos núcleos de tensores (muda as respostas), cópia adaptativa, tirar a placa do estado P2, avisos de progresso da leitura |
| Mostrar ao modelo os erros, não os avisos | **Feito na 1.7.0.** Um `dotnet build` de 90 mil letras virou 6 mil: erros sem repetir, agrupados por mensagem. Falta medir se o modelo conserta melhor |
| Medir o trecho do erro na conferência | Entrou na 1.6.0 sem medida na prova |

## Depois: séries 10 e 20 (decidido em 2027-01-01: só quando a série 30 estiver acertada)

| O quê | O que se sabe |
|---|---|
| O aplicativo reconhecer a placa e baixar o motor certo | Primeiro passo: serve à série 10 e deve servir à 20. Marcar como experimental até alguém medir |
| Série 10 (`sm_61`) | O motor de origem (jan-bures e Michionlion) já foi feito para a GTX 1060 de 6 GB: 44 tokens/s medidos pelo autor. Levar `--copy-draft`; o kernel só de Q4, só medindo |
| Série 20 (`sm_75`) | O nosso motor não roda: o `mma.sync` `m16n8k32` exige `sm_80` (conferido no `ptxas`). O da série 10 deve rodar. Uma versão própria usaria `m8n8k16`, a conferir |
| Falta | Uma placa de 6 GB ou mais de cada série para medir. Na RTX 3060 Laptop os núcleos de IA deram 16% na escrita e 22% na leitura; na 20 espera-se menos |
