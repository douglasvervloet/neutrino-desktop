# DevJR

[English](README.md) · **Português** · [Español](README.es.md)

> Seu desenvolvedor júnior local: planeja, programa e testa na sua placa de vídeo, e chama você quando trava.

**Powered by Neutrino, Fermion Research.** Este projeto não é oficial da Fermion. Até a versão 1.9.0 ele se chamava Neutrino Desktop, e Junior N até a 1.12.0.

Janela para conversar com o Neutrino-2 no próprio computador, no Windows e no Linux. Liga o modelo sozinha ao enviar a primeira mensagem e o desliga ao fechar.

- **Motores**: em Configurações, aba Motor (ou no estado, no pé da barra lateral), com uma descrição de cada um, os downloads e o diagnóstico. A lista fica no `neutrino.json`; `Descricao` muda o texto de um motor seu. O sino só mostra versões novas.
- **Programar numa pasta**: escolha a pasta e peça. O modelo lê e grava os arquivos dela; ao terminar, o programa roda o comando da pasta (como `dotnet test`) e devolve o erro para ele corrigir, até 10 vezes ou até o mesmo erro voltar três vezes seguidas. A conferência é opcional: um clique no comando liga ou desliga. **Ver mudanças** mostra o que saiu e o que entrou em cada arquivo, para manter ou desfazer um a um; **Desfazer** volta todos. Num projeto grande ele procura por palavra e lê só o trecho. O comando roda no seu computador com as suas permissões, sobre código escrito pelo modelo: use numa pasta sua e revise o resultado, inclusive os testes que ele escreve.
- **Etapas**: um pedido grande numa pasta (ou que cita um arquivo com o enunciado) vira uma lista de itens e até 8 etapas. Ele faz uma por vez, confere e anota o que ficou pronto. No fim, um revisor em conversa separada confere item por item: só aprova mostrando a linha do código, e o que faltar volta para ser feito. Se parar no meio, escreva `continue`.
- **Orientar**: escreva durante o trabalho; o recado entra no próximo passo. Com o relógio (ou Ctrl+Enter), o pedido fica na fila e começa quando o atual acabar; depois de um erro, a fila espera você.
- **Opções da pasta** (os três pontos): mudar o comando, ver e corrigir o plano antes de começar, gravar no Git cada etapa pronta (só os arquivos que o modelo mudou), **enviar ao GitHub** e escrever as regras da pasta, num `DEVJR.md` lido em todo pedido (um `AGENTS.md` que já exista também serve).
- **Corrigir apontando**: em Ver mudanças, clique numa linha e diga o que mudar. Na foto de uma tela, clique no defeito: o modelo recebe o nome do controle e, com o leitor de fotos, a foto marcada.
- **Editor**: abre os arquivos da pasta ao lado da conversa, com cores. Selecione um trecho para pedir uma mudança só nele. O modelo fica sabendo do que você salvou, e nada é gravado por cima de um arquivo que mudou no disco.
- **Programas de console**: com a opção Abrir, ele roda uma cópia com os argumentos, os arquivos e as respostas de cada caso e compara a saída com a que o pedido exige. Reconhece C#, VB .NET, F#, Python, JavaScript, TypeScript (com `node` no `package.json`), Java sem Maven nem Gradle, Go, Rust, C e C++ sem CMake nem Makefile, Ruby, PHP, Dart, Kotlin, Perl, Lua e R, quando o que os roda está instalado. Bancos de dados e arquivos de mais de 20 MB não vão para a cópia.
- **APIs**: um servidor sem página em ASP.NET (C# ou VB .NET), Python ou Node é ligado numa cópia com os dados vazios. Ele faz os pedidos em sequência e confere o status e a resposta. A cópia recebe a ordem de não sair para a internet, mas um programa pode ignorá-la.
- **Solução com vários projetos**: se o programa não está na pasta escolhida, ele é procurado até duas pastas abaixo. Entre vários, vale o de janelas, depois a API, a página e o de console.
- **Apagar**: o modelo só apaga arquivos que ele mesmo criou no pedido. Os seus, nunca.
- **Banco num servidor**: se o projeto fala de SQL Server, Oracle, PostgreSQL, MySQL ou MongoDB, o programa não é aberto nem testado, porque o teste gravaria nos dados de verdade. Ele só compila.
- **Scripts**: numa pasta de PowerShell, bash ou .bat, a conferência lê os arquivos sem executar e aponta erro de escrita, parâmetro que o cmdlet não tem, marca que falta e fim de linha errado. Com a opção Abrir, ele também roda o script de verdade, isolado: só numa pasta de teste, sem rede, sem registro, sem serviços e sem ver os seus arquivos. No Windows, PowerShell e .bat usam o AppContainer do próprio sistema; bash, e tudo no Linux, usa o `bubblewrap` (no Windows, dentro do WSL). O que precisa do computador de verdade aparece como não provado.
- **Guias e ajuda**: guias curtos de SQL Server, Oracle, PostgreSQL, PowerShell, bash, .bat, ASP clássico, VB .NET, F#, C e C++, Unity e React vêm no aplicativo, e a ajuda dos comandos vem do próprio computador. Nada disso usa a internet.
- **Programas protegidos**: o programa em teste roda numa cópia da pasta e só grava ali. O Windows (ou o `bubblewrap`, no Linux) recusa apagar, mudar ou criar arquivos em outros lugares, gravar no registro e criar tarefas. Ele ainda pode ler o computador e usar a rede, de que precisa para funcionar. Nos programas com janelas do Windows, nos em VB .NET e quando o Python ou o Node está instalado só para a sua conta, ou se o DevJR está dentro da sua pasta de usuário, a proteção é menor: o programa ainda pode fechar outros programas seus. No Windows, pendrives e discos em FAT32 ou exFAT ficam sem proteção: esses formatos não guardam permissões. O comando de conferência (`dotnet build`, `npm test`...) roda na própria pasta do projeto, sem essa proteção.
- **Linguagens**: reconhece as da tabela abaixo, sugere o comando de costume e avisa se o programa dele não está instalado. O teste das classes é só do C#, e a consulta às bibliotecas, do .NET; usar as telas, do Windows Forms e da web.
- **Unity**: reconhece o projeto, deixa de fora o que o Unity gera e confere os scripts sem abrir o Unity: a sintaxe no C# 9, nome de método que ele nunca chamaria, `new` num MonoBehaviour, arquivo com outro nome, pacote que falta. Se um nome da biblioteca do Unity existe, só lá dentro.
- **Páginas da web**: com a opção Abrir, ele abre a página num navegador escondido (Edge ou Chrome, com perfil vazio), procura erros, botões cobertos e texto cortado no tamanho de computador e no de celular, e usa a página como uma pessoa. Serve para páginas só de arquivos e para servidores em ASP.NET, Python e Node; também para React montado com Vite ou Create React App, com as bibliotecas já instaladas: o servidor de dados não é ligado, e o roteiro diz o que ele responderia. Next e Angular ainda não.
- **Usar as telas**: em Windows Forms, com a opção Abrir, ele preenche, clica e confere o resultado numa cópia do programa com dados vazios.
- **Abrir e testar** (desligado de início; o teste das classes é só do .NET): ligue **Abrir** ao lado do comando da pasta. Quando o código compila, o aplicativo roda um teste curto escrito pelo modelo, numa pasta à parte. Se o programa tem janelas, abre antes uma cópia dele, entra nas telas pelos botões da primeira (menos os de apagar, enviar e parecidos) e aponta erro, controle cortado ou fora da área (Windows Forms). Se o pedido mexeu em tela e o leitor de fotos está instalado, o modelo também vê as telas. É código escrito pelo modelo, com os limites de **Programas protegidos**.
- **Lições**: quando um erro é consertado e tudo passa, o modelo anota uma regra curta para não repeti-lo. O peso sobe quando o erro volta ou a lição ajuda, e desce quando não ajuda; as mais pesadas vão no começo de cada pedido. Nas Configurações dá para corrigir, apagar e mudar o peso (0 desliga). Ficam só no seu computador.
- **Fotos**: anexe, arraste ou cole uma foto e pergunte sobre ela. Precisa do leitor de fotos (636 MB, parte do [Inkling-2-Mini](https://huggingface.co/thinkingmachines/Inkling-2-Mini), Apache-2.0): em Configurações, aba Motor, clique em **Baixar** na linha **Leitor de fotos**. Não ocupa mais memória da placa. Ele erra detalhes: confira o que for importante.
- **Internet**: o botão do globo deixa o modelo pesquisar naquela conversa (pelo DuckDuckGo) e ler as páginas achadas. Vem desligado: ligado, o que ele pesquisa sai do seu computador. Com uma pasta aberta, não liga.
- **Sites confiáveis**: programando numa pasta, se o mesmo erro aparece duas vezes, o aplicativo pergunta se pode pesquisá-lo. Você vê o texto antes (o código do erro e os nomes citados, sem os que ele reconhece como do seu projeto), pode mudá-lo ou recusar, e só os sites da lista são lidos. Erros de .NET vão para a busca oficial da Microsoft, e os outros para o DuckDuckGo. A lista se muda nas Configurações; vazia, ele nunca pergunta.
- **Conversa longa**: quando passa de 70% do que cabe, o começo vira um resumo e a conversa continua.
- **PDF, Office e texto**: anexe ou arraste um PDF, um documento do Word, do Excel ou do PowerPoint (.docx, .xlsx, .pptx) ou um arquivo de texto. Vai o texto que couber: das planilhas, também as fórmulas; dos slides, também as notas. Os que estão na pasta do projeto ele lê sozinho. Digitalizado (só imagem), com senha ou no formato antigo (.doc, .xls, .ppt) não serve.
- **Tokens**: embaixo de cada resposta, o total do pedido, com todas as idas ao modelo; com o mouse em cima, quantos foram lidos, escritos e reaproveitados.
- **Círculo da conversa**: enche conforme a conversa ocupa a memória do modelo. Clique nele para ver os números e compactar: o começo vira um resumo, e a última pergunta e a resposta ficam inteiras. Passando de 70%, isso acontece sozinho.
- **Configurações** (Ctrl+,): uma chave para cada recurso. Veja a [lista completa](#configurações).
- **GitHub**: o botão da pasta baixa um projeto (`dono/projeto`) e as opções da pasta enviam o trabalho. Antes, você vê cada gravação e arquivo que vai sair; o envio é num ramo à parte, nunca no principal, e abre o pedido de mudança preenchido para você confirmar no site. Usa a conta do Git do computador; o aplicativo não guarda senha.
- **Ajuda de outra IA**: se o DevJR trava no mesmo erro, pode perguntar ao Claude, ao GPT ou ao Gemini. Desligada de início. Vão só o erro e as últimas mudanças, num texto que você vê, pode mudar ou recusar.
- **Placa quente**: com 87 °C ou mais por 30 segundos, o motor para onde está e continua sozinho aos 78 °C, sem perder a resposta. **Continuar** segue sem esperar.
- **Diagnóstico**: na aba Motor das Configurações, copia a placa, a memória e a velocidade das últimas respostas, sem conversas nem caminhos.
- **Instruções**: um texto que vale para toda conversa.
- **Exportar**: no menu da conversa, salva em Markdown.
- **Monitor da placa**: uso, memória e temperatura embaixo à esquerda, com o gráfico dos últimos 3 minutos.
- **Iniciar e Parar**: carregam o modelo na placa e liberam a memória dela.
- **Notificação**: avisa quando a resposta fica pronta e a janela não está na frente.
- **Download**: na mesma aba, baixa o motor (GitHub) e o modelo (Hugging Face) quando faltam ou quando sai versão nova. Só com o seu clique; o arquivo é conferido antes de usar e um download interrompido continua de onde parou.
- **Atualizações**: ao abrir, o aplicativo avisa se saiu versão nova dele ou do motor e pergunta se pode atualizar. O sino mostra o que é novo, inclusive versões do modelo e dos motores.
- **Privacidade**: as conversas ficam na pasta `conversas`. A internet só é usada na conversa em que você a liga, na pesquisa de um erro ou no pedido de ajuda que você autoriza, ao baixar ou enviar um projeto do GitHub, para ver as versões e para baixar o motor e o modelo (GitHub, PyPI e Hugging Face).

## Configurações

Abra pelo botão ao lado do lápis ou com Ctrl+vírgula. Cada opção vale na hora e traz uma dica com o mouse em cima. Tudo vem ligado, menos o modo silencioso e a ajuda de outra IA.

| Aba | Opção | O que faz |
|---|---|---|
| Geral | Idioma | Português, inglês ou espanhol, na tela e nas respostas. Em Sistema, segue o do computador |
| Geral | Tema | As cores claras ou escuras da janela. Em Sistema, acompanha o computador |
| Geral | Tamanho da tela | Aumenta ou diminui letras, botões e espaços, de 80% a 200%. Também com Ctrl + e Ctrl −; Ctrl 0 volta a 100% |
| Geral | Memória da placa | **Velocidade**: escreve mais rápido, com o modelo auxiliar. **Contexto**: a maior conversa que couber. **Automático**: começa na velocidade e muda quando a conversa cresce. Só no nosso motor |
| Geral | Modo silencioso | A placa gasta e esquenta menos. Na RTX 3060 Laptop, 87 W em vez de 129, escrevendo 12% mais devagar. Vale para todos os programas do computador (jogos e vídeos também), até você desligar ou fechar o DevJR. O sistema pede a permissão de administrador ao ligar. Começa desligado |
| Geral | Compactar a conversa sozinho | Aos 70% do que cabe, o começo da conversa vira um resumo, e ela continua sem recomeçar |
| Geral | Avisar quando terminar | Mostra uma notificação quando a resposta fica pronta e a janela não está na frente |
| Geral | Avisar de versão nova ao abrir | Se saiu versão nova do aplicativo ou do motor, pergunta se pode atualizar |
| Geral | Pausar com a placa quente | Com 87 °C por 30 segundos, o motor para; aos 78 °C, continua de onde estava |
| Motor | Lista de motores | Escolhe qual motor abre o modelo, com uma descrição de cada um |
| Motor | Downloads | Motor, modelo, modelo auxiliar e leitor de fotos, com o tamanho de cada um: baixar, atualizar ou cancelar |
| Motor | Pasta do modelo | Onde ficam os arquivos do modelo. Se você já os tem, escolha a pasta deles |
| Motor | Diagnóstico | Copia a placa, as versões e o que houve de errado, sem as suas conversas |
| Internet | Pesquisar na internet | Mostra o botão do globo. Com ele ligado numa conversa, o modelo pesquisa e lê páginas |
| Internet | Pesquisar erros repetidos | Se o mesmo erro aparece duas vezes, mostra o texto e pergunta se pode pesquisá-lo nos sites confiáveis |
| Internet | Sites confiáveis | Os únicos sites lidos ao pesquisar um erro |
| Programar | Dividir em etapas | Um pedido grande vira uma lista de itens e até 8 etapas, feitas e conferidas uma por vez |
| Programar | Corrigir erros sozinho | Roda o comando da pasta e conserta os erros, até 10 tentativas. Desligado, só mostra o erro |
| Programar | Testar o programa | Com a opção Abrir da pasta, prova o código num teste curto ou roda o programa de console |
| Programar | Usar as telas | Com a opção Abrir da pasta, preenche, clica e confere o resultado numa cópia com dados vazios |
| Programar | Olhar as fotos das telas | Com o leitor de fotos, o modelo procura defeitos nas telas do programa |
| Programar | Revisar item por item | No fim das etapas, confere cada item do pedido no código, e o que faltar volta para ser feito |
| Programar | Aprender com os erros | Guarda uma regra curta de cada erro consertado e a usa nos próximos pedidos |
| Programar | Lições | Corrigir, apagar ou mudar o peso de cada regra aprendida |
| IAs | Pedir ajuda a | Claude, GPT ou Gemini, quando o mesmo erro volta 3 vezes. Mostra a pergunta e só envia com o seu sim. Vem em Nenhuma |
| IAs | Ligação | **Programa** usa a conta do que já está instalado (Claude Code, Codex ou Antigravity). **Chave** usa a API sem instalar nada e é cobrada por uso |
| IAs | Chave e Modelo | A chave fica só neste computador, fora do `neutrino.json`: no Windows, cifrada para a sua conta; no Linux, num arquivo que só você lê |
| IAs | Testar | Envia uma frase curta para ver se a IA responde |

## Linguagens testadas

O que foi rodado de verdade no aplicativo, na versão 1.14.0:

| Linguagem | Situação |
|---|---|
| C#, VB .NET, F# | Compila e roda os casos de teste. Em C#, também testa as classes |
| Windows Forms (C#) | Usa as telas: preenche, clica e confere |
| ASP.NET (C# e VB .NET), Flask, Node | Liga uma cópia do servidor e confere as respostas |
| Python, JavaScript, TypeScript, Java | Roda os casos de teste |
| C e C++ | Roda os casos de teste. Provado com o Clang; com o Visual Studio, não |
| HTML, React (Vite e Create React App) | Abre a página, procura erros e usa como uma pessoa |
| PowerShell, .bat, bash | Confere sem executar e roda isolado |
| Unity | Confere os scripts sem o Unity; o jogo, só abrindo lá |
| Perl | Confere no Windows. Roda no Linux; o que vem com o Git não roda na proteção do Windows |
| Go, Rust, PHP, Ruby, Dart, Swift, Kotlin, Lua, R | Reconhece e, menos em R, sugere o comando; **ainda não rodadas** |
| SQL Server, Oracle, PostgreSQL, ASP clássico | Só o guia, sem conferência |
| Word, Excel, PowerPoint (.docx, .xlsx, .pptx) | Lê o texto, as tabelas e as fórmulas. Não edita |

## Usar

**[Baixar a versão mais nova](../../releases/latest)**

1. Precisa de uma placa NVIDIA da série RTX 30 com 6 GB ou mais, do driver atualizado e de uns 6 GB livres no disco.
2. **Windows**: extraia o `DevJR-windows.zip` numa pasta sua (fora de `Arquivos de Programas`) e abra o `DevJR.exe`. O aviso de programa desconhecido aparece porque ele não é assinado.
   **Linux**: ponha o `DevJR-x86_64.AppImage` numa pasta só dele, marque como executável e abra. Precisa do WebKitGTK (Ubuntu: `sudo apt install libwebkit2gtk-4.1-0`).
3. Na primeira vez, a tela mostra o que falta e um botão: **Baixar tudo** (5 GB). Se a internet cair, ele espera e continua de onde parou. Se você já tem o modelo, use **Mudar a pasta**.
4. Quando termina, o modelo liga sozinho, em uns 10 segundos. Escreva.

O modelo auxiliar (138 MB, da Fermion) vem junto: ele adianta palavras, e o modelo só confere. A escrita fica mais rápida e as respostas não mudam. O leitor de fotos (636 MB) é opcional. Tudo também se baixa depois, em Configurações, na aba Motor.

Numa RTX 3060 de 6 GB, com a placa livre:

| Memória da placa | Conversa | Código novo |
|---|---|---|
| Velocidade | 64 mil tokens | uns 175 tokens por segundo |
| Contexto | 98 mil tokens | uns 100 tokens por segundo |
| Outro programa usando parte da placa | 32 mil tokens | uns 110 tokens por segundo |

Trocar de um para o outro abre o motor de novo na próxima pergunta, e ele relê a conversa: uns 80 segundos para 60 mil tokens. Se outro programa tomar a placa no meio do uso, a escrita fica mais lenta até a pergunta seguinte, quando o aplicativo abre o motor de novo.

Uma versão nova sai sozinha: basta mudar o `<Version>` do `DevJR.csproj` no `main`.

## Usar o DevJR em outros programas

Com o motor ligado (**Iniciar**), qualquer programa deste computador que aceite um servidor no formato da OpenAI pode usar o modelo:

| Campo | Valor |
|---|---|
| Endereço | `http://127.0.0.1:8098/v1` |
| Modelo | `neutrino-2` |
| Chave | Qualquer texto; não é conferida |

Para testar:

```bash
curl http://127.0.0.1:8098/v1/chat/completions -H "Content-Type: application/json" -d '{"messages":[{"role":"user","content":"17*3?"}]}'
```

- Só atende o próprio computador. A porta se muda em `PortaDoMotor`, no `neutrino.json`.
- O outro programa fala direto com o modelo: etapas, conferência, pastas e pesquisa são do aplicativo e não vão junto.
- Programas que só falam o formato da Anthropic, como o Claude Code, não ligam.

## Gerar

Precisa do .NET 10.

```powershell
pwsh ferramentas\publicar.ps1 -Destino D:\DevJR
```

O `neutrino.json`, ao lado do executável, guarda os motores e os componentes (veja `neutrino.exemplo.json`). Nos caminhos valem `{pasta}`, `{modelo}`, `{porta}`, `{contexto}` e `{kv}`.

## Gerar para Linux

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:DebugType=none -o saida/linux
bash ferramentas/montar-appimage.sh saida/linux saida/DevJR-x86_64.AppImage appimagetool-x86_64.AppImage
```

Para usar: `sudo apt install libwebkit2gtk-4.1-0`.

## Arquivos

| Arquivo | O que faz |
|---|---|
| `Programa.cs` | Abre o servidor e a janela; a segunda abertura só mostra a primeira |
| `Janela.cs` | A janela com o navegador embutido (Avalonia) |
| `Servidor.cs` | Entrega a tela, guarda as conversas e repassa os pedidos; só atende este computador |
| `Motor.cs` | Liga e desliga o motor e mede a placa |
| `Internet.cs` | A pesquisa e a leitura de páginas, só de endereços públicos |
| `SitesConfiaveis.cs` | A lista de sites em que um erro pode ser pesquisado |
| `NomesDasBibliotecas.cs` | O nome certo, nas bibliotecas do .NET do computador, quando o modelo inventa um |
| `MapaDoProjeto.cs` | As classes, funções e tabelas de cada arquivo, para o modelo não reler tudo |
| `SaidaDoComando.cs` | Os erros de um comando que falhou, sem avisos nem repetição |
| `Projeto.cs` | As ferramentas de programar: buscar, ler, gravar, conferir, mostrar o que mudou e desfazer, só nas pastas escolhidas |
| `Projeto.GitHub.cs` | Baixar um projeto do GitHub, mostrar o que falta enviar e enviar num ramo |
| `Projeto.Pessoa.cs` | O que a pessoa faz na pasta: editar, escrever as regras e gravar no Git |
| `Projeto.Console.cs` | Roda uma cópia de um programa de console e compara a saída |
| `ProgramaDeConsole.cs` | Por onde começa o programa de console de cada linguagem e como rodá-lo |
| `ApiDoProjeto.cs` | Liga a cópia de um servidor sem página, faz os pedidos e confere as respostas |
| `PaginaMontada.cs` | Monta uma página em React e faz o papel do servidor de dados |
| `DadosDeVerdade.cs` | Acha o projeto que gravaria num banco de verdade |
| `ScriptsDoProjeto.cs` | Confere scripts sem executar, mostra a ajuda de um comando e os guias |
| `ScriptIsolado.cs` | Como rodar cada script isolado, e o que nele é defeito ou só foi barrado |
| `AreaIsolada.cs` | O isolamento do Windows (AppContainer): permissões, ambiente limpo e limites |
| `modelos/Guias.txt` | Os guias curtos de cada tecnologia |
| `Linguagens.cs` | A linguagem do projeto e o comando de costume |
| `PaginaDoProjeto.cs` | Descobre como abrir a página do projeto, liga uma cópia, mede, fotografa e segue o roteiro |
| `Navegador.cs` | O navegador escondido |
| `modelos/` | Telas e páginas prontas, e o código posto na cópia para medir e usar |
| `AreaEscondida.cs` | Abre os programas testados numa área de trabalho que ninguém vê |
| `TelasDoPrograma.cs` | Abre as telas de um programa do Windows, mede os controles e fotografa |
| `Processos.cs` | Encerra junto com o aplicativo os programas que ele abriu |
| `TesteDeUso.cs` | Monta, fora da pasta da pessoa, o teste que o modelo escreveu |
| `Licoes.cs` | O caderno de lições e os pesos |
| `LeitorDePdf.cs` | O texto do PDF, com o [PdfPig](https://github.com/UglyToad/PdfPig) (Apache-2.0) |
| `LeitorDoOffice.cs` | O texto dos documentos do Word, do Excel e do PowerPoint |
| `ProgramaProtegido.cs` | Como rodar o programa em teste sem que ele grave fora da cópia |
| `ProjetoUnity.cs` | A conferência dos scripts do Unity sem o Unity |
| `CompiladorDeC.cs` | O compilador de C e C++ que houver no computador |
| `GuardaTermico.cs` | Para o motor com a placa quente e solta quando esfria |
| `ZoomDaTela.cs` | O tamanho da tela, pedido ao WebView2 ou ao WebKit |
| `idiomas.js` | A tela em inglês e espanhol: um texto novo ganha uma linha em `TEXTOS` |
| `OutrasIas.cs` | A ajuda do Claude, do GPT e do Gemini, pelo programa ou pela chave, e o cofre das chaves |
| `Notificacao.cs` | A notificação do sistema |
| `Baixador.cs` | Baixa o motor e o modelo e confere o SHA-256 |
| `Atualizacoes.cs` | Compara as versões instaladas com as publicadas |
| `Configuracao.cs` | O `neutrino.json` |
| `tela.html` | A tela e o trabalho do modelo |
| `fontes/` | Hanken Grotesk e Source Serif 4, com a licença OFL de cada uma |
| `pessoa.js` | Orientar, fila, plano, regras, comentários, fotos e editor |
| `ferramentas/montar-appimage.sh` | Monta o pacote do Linux |
| `devjr.svg` | O ícone |
| `ferramentas/icone.ps1` | Gera o `devjr.ico` e o `devjr.png` a partir dele |

## De quem é cada parte

O modelo é da [Fermion Research](https://huggingface.co/FermionResearch/Neutrino-2) e vem direto de lá, com a licença deles. O motor é o [rtx30-engine-for-neutrino2](https://github.com/douglasvervloet/rtx30-engine-for-neutrino2), feito sobre o de [Jan Bures](https://github.com/jan-bures/neutrino2-pascal) e o de [Michionlion](https://github.com/Michionlion/neutrino2-pascal). A janela usa [Avalonia](https://github.com/AvaloniaUI/Avalonia), [SkiaSharp e HarfBuzzSharp](https://github.com/mono/SkiaSharp) (MIT), [ANGLE](https://github.com/google/angle) (BSD) e [.NET](https://github.com/dotnet/runtime) (MIT). Este projeto não é oficial da Fermion.
