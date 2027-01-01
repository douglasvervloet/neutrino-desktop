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
| Dividir pedido grande em etapas | Em etapas ele grava; de uma vez, não. Propor as etapas e fazer uma por vez |
| Rodar o programa, não só compilar | **Feito na 1.7.0, a publicar; só .NET, com a opção Abrir ligada.** Abre uma cópia, mede os controles de cada tela e manda as fotos ao modelo quando o pedido mexeu em tela; roda um teste curto escrito por ele numa pasta à parte |
| Caderno de lições com pesos (ideia do usuário, 2027-01-01) | **Feito na 1.7.0, a publicar.** Uma regra por erro consertado; o peso sobe quando o erro volta ou a lição ajuda e desce quando não ajuda. Falta medir o ganho |
| O mesmo para outras linguagens (pedido do usuário, 2027-01-01: conversar depois) | Hoje só o .NET tem consulta de tipos, sugestão de nomes, teste de uso e abrir o programa. O mapa do projeto, a conferência pelo comando e o caderno já valem para todas. Ver o que cada uma precisa: Python, JavaScript e páginas da web (aí a visão ajuda) |
| Limite de passos | **Feito na 1.7.0, a publicar:** de 60 para 120 idas, com lembrete de conferir a cada 8 mudanças |
| Pesquisar o erro na internet antes de pedir ajuda (ideia do usuário, 2027-01-01) | **Feito na 1.7.0, a publicar.** No segundo erro igual, pergunta; só lê a lista de sites confiáveis, que a pessoa muda no menu do estado. Erro de .NET vai à busca oficial da Microsoft (`learn.microsoft.com/api/mcp`, sem chave, 0,6 s); o resto, ao DuckDuckGo, que recusa depois de umas sete pesquisas seguidas. Google descartado: a API de busca fechou para clientes novos e acaba em 2027-01-01 |
| Procurar o nome certo nas bibliotecas do PC | **Feito na 1.7.0, a publicar.** Depois de cada conferência que falha, 0,2 s. Num projeto de teste achou `Color`, `SelectionMode`, `Multiline`, `ToInt32` e os do `DataGridView`; fica de fora o nome que falta dentro da própria classe (`BackgroundColor` numa tela). Falta medir o ganho |
| Mais ferramentas para compensar o tamanho do modelo (pedido do usuário, 2027-01-01) | **Feitos na 1.7.0, a publicar:** trocar em todos os arquivos de uma vez; a linha do código junto de cada erro; aviso quando ele relê sem mudar nada (o aplicativo apagava as leituras antigas e ele recomeçava a ler tudo). Também: cada arquivo é conferido ao ser gravado, antes que o engano seja copiado para os outros, e o erro traz a troca pronta. Consulta de um tipo do .NET antes de usar (`ver_tipo`) e mapa do projeto com classes e métodos. Faltam, na ordem: etapas com lista de tarefas; rodar o programa e ver o erro |
| Pedir ajuda a outra IA (ideia do usuário, 2027-01-01) | Escolha dele: automática, pedindo autorização. Quando trava (mesmo erro 3 vezes), o trabalho pausa e mostra o que vai sair (erro, trecho, o que já tentou); com o sim, envia, recebe a dica e continua. Desligada de início, com a chave da pessoa e limite de pedidos por trabalho. IAs: Claude, GPT e Antigravity (escolha dele). Documentação lida em 2027-01-01: `agy -p` (Antigravity) pode ser chamado por outro programa com a própria conta, sem alterar o programa (FAQ); `claude -p` aceita a assinatura do dono do PC, mas quem distribui um programa deve usar chave; `codex exec` aceita a conta ChatGPT, e a OpenAI recomenda chave para uso por programas |
| Mostrar ao modelo os erros, não os avisos | **Feito na 1.7.0, a publicar.** Um `dotnet build` de 90 mil letras virou 6 mil: erros sem repetir, agrupados por mensagem. Falta medir se o modelo conserta melhor |
| Medir o trecho do erro na conferência | Entrou na 1.6.0 sem medida na prova |

## Depois: séries 10 e 20 (decidido em 2027-01-01: só quando a série 30 estiver acertada)

| O quê | O que se sabe |
|---|---|
| O aplicativo reconhecer a placa e baixar o motor certo | Primeiro passo: serve à série 10 e deve servir à 20. Marcar como experimental até alguém medir |
| Série 10 (`sm_61`) | O motor de origem (jan-bures e Michionlion) já foi feito para a GTX 1060 de 6 GB: 44 tokens/s medidos pelo autor. Levar `--copy-draft`; o kernel só de Q4, só medindo |
| Série 20 (`sm_75`) | O nosso motor não roda: o `mma.sync` `m16n8k32` exige `sm_80` (conferido no `ptxas`). O da série 10 deve rodar. Uma versão própria usaria `m8n8k16`, a conferir |
| Falta | Uma placa de 6 GB ou mais de cada série para medir. Na RTX 3060 Laptop os núcleos de IA deram 16% na escrita e 22% na leitura; na 20 espera-se menos |
