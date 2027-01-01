# Neutrino Desktop

Janela para conversar com o Neutrino-2 no próprio computador, no Windows e no Linux. Liga o modelo sozinha ao enviar a primeira mensagem e o desliga ao fechar.

- **Motores**: clique no estado, no pé da barra lateral, para trocar. A lista fica no `neutrino.json`.
- **Programar numa pasta**: escolha a pasta e peça. O modelo lê e grava os arquivos dela; ao terminar, o programa roda o comando da pasta (como `dotnet test`) e devolve o erro para ele corrigir, até 4 vezes. A conferência é opcional: um clique no comando liga ou desliga. **Ver mudanças** mostra o que saiu e o que entrou em cada arquivo, para manter ou desfazer um a um; **Desfazer** volta todos. Num projeto grande ele procura por palavra e lê só o trecho. O comando roda no seu computador com as suas permissões, sobre código escrito pelo modelo: use numa pasta sua e revise o resultado, inclusive os testes que ele escreve.
- **Abrir e testar** (só .NET, desligado de início): ligue **Abrir** ao lado do comando da pasta. Quando o código compila, o aplicativo roda um teste curto escrito pelo modelo, numa pasta à parte. Se o programa tem janelas, abre antes uma cópia dele, entra nas telas pelos botões da primeira (menos os de apagar, enviar e parecidos) e aponta erro, controle cortado ou fora da área (Windows Forms). Se o pedido mexeu em tela e o leitor de fotos está instalado, o modelo também vê as telas. É código escrito pelo modelo, rodando com as suas permissões.
- **Lições**: quando um erro é consertado e tudo passa, o modelo anota uma regra curta para não repeti-lo. O peso sobe quando o erro volta ou a lição ajuda, e desce quando não ajuda; as mais pesadas vão no começo de cada pedido. No menu do estado dá para corrigir, apagar e mudar o peso (0 desliga). Ficam só no seu computador.
- **Fotos**: anexe, arraste ou cole uma foto e pergunte sobre ela. Precisa do leitor de fotos (607 MB, parte do [Inkling-2-Mini](https://huggingface.co/thinkingmachines/Inkling-2-Mini), Apache-2.0): clique no estado e escolha **Baixar o leitor de fotos**. Não ocupa mais memória da placa. Ele erra detalhes: confira o que for importante.
- **Internet**: o botão do globo deixa o modelo pesquisar naquela conversa (pelo DuckDuckGo) e ler as páginas achadas. Vem desligado: ligado, o que ele pesquisa sai do seu computador. Com uma pasta aberta, não liga.
- **Sites confiáveis**: programando numa pasta, se o mesmo erro aparece duas vezes, o aplicativo pergunta se pode pesquisá-lo. Você vê o texto antes (o código do erro e os nomes citados, sem os que ele reconhece como do seu projeto), pode mudá-lo ou recusar, e só os sites da lista são lidos. Erros de .NET vão para a busca oficial da Microsoft, e os outros para o DuckDuckGo. A lista se muda no menu do estado; vazia, ele nunca pergunta.
- **Conversa longa**: quando passa de 70% do que cabe, o começo vira um resumo e a conversa continua.
- **PDF e texto**: anexe ou arraste um PDF ou um arquivo de texto. Do PDF vai o texto das páginas que couberem; digitalizado (só imagem) não serve.
- **Diagnóstico**: no menu do estado, copia a placa, a memória e a velocidade das últimas respostas, sem conversas nem caminhos.
- **Instruções**: um texto que vale para toda conversa.
- **Uso e exportação**: a porcentagem ao lado do raciocínio mostra quanto da conversa já foi usado; no menu da conversa, **Exportar** a salva em Markdown.
- **Monitor da placa**: uso, memória e temperatura embaixo à esquerda, com o gráfico dos últimos 3 minutos.
- **Iniciar e Parar**: carregam o modelo na placa e liberam a memória dela.
- **Notificação**: avisa quando a resposta fica pronta e a janela não está na frente.
- **Download**: no mesmo menu, baixa o motor (GitHub) e o modelo (Hugging Face) quando faltam ou quando sai versão nova. Só com o seu clique; o arquivo é conferido antes de usar e um download interrompido continua de onde parou.
- **Atualizações**: o sino atualiza o aplicativo com um clique e mostra quando sai versão nova do modelo ou dos motores.
- **Privacidade**: as conversas ficam na pasta `conversas`. A internet só é usada na conversa em que você a liga, na pesquisa de um erro que você autoriza, para ver as versões e para baixar o motor e o modelo (GitHub, PyPI e Hugging Face).

## Usar

**[Baixar a versão mais nova](../../releases/latest)**

1. Precisa de uma placa NVIDIA da série RTX 30 com 6 GB ou mais, do driver atualizado e de uns 6 GB livres no disco.
2. **Windows**: extraia o `Neutrino-windows.zip` numa pasta sua (fora de `Arquivos de Programas`) e abra o `Neutrino.exe`. O aviso de programa desconhecido aparece porque ele não é assinado.
   **Linux**: ponha o `Neutrino-x86_64.AppImage` numa pasta só dele, marque como executável e abra. Precisa do WebKitGTK (Ubuntu: `sudo apt install libwebkit2gtk-4.1-0`).
3. Clique no estado, no pé da barra lateral, e escolha **Baixar o motor** e depois **Baixar o modelo** (4,8 GB).
4. Escreva. A primeira mensagem liga o modelo, em uns 10 segundos.

Com 10 GB ou mais de memória na placa, a conversa passa de 32 mil para 64 mil tokens.

Uma versão nova sai sozinha: basta mudar o `<Version>` do `NeutrinoDesktop.csproj` no `main`.

## Gerar

Precisa do .NET 10.

```powershell
pwsh ferramentas\publicar.ps1 -Destino D:\IA\Aplicativo
```

O `neutrino.json`, ao lado do executável, guarda os motores e os componentes (veja `neutrino.exemplo.json`). Nos caminhos valem `{pasta}`, `{modelo}`, `{porta}`, `{contexto}` e `{kv}`.

## Gerar para Linux

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:DebugType=none -o saida/linux
bash ferramentas/montar-appimage.sh saida/linux saida/Neutrino-x86_64.AppImage appimagetool-x86_64.AppImage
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
| `TelasDoPrograma.cs` | Abre as telas de um programa do Windows, mede os controles e fotografa |
| `TesteDeUso.cs` | Monta, fora da pasta da pessoa, o teste que o modelo escreveu |
| `Licoes.cs` | O caderno de lições e os pesos |
| `LeitorDePdf.cs` | O texto do PDF, com o [PdfPig](https://github.com/UglyToad/PdfPig) (Apache-2.0) |
| `Notificacao.cs` | A notificação do sistema |
| `Baixador.cs` | Baixa o motor e o modelo e confere o SHA-256 |
| `Atualizacoes.cs` | Compara as versões instaladas com as publicadas |
| `Configuracao.cs` | O `neutrino.json` |
| `tela.html` | A tela inteira |
| `ferramentas/montar-appimage.sh` | Monta o pacote do Linux |
| `ferramentas/icone.ps1` | Desenha o ícone |

## De quem é cada parte

O modelo é da [Fermion Research](https://huggingface.co/FermionResearch/Neutrino-2) e vem direto de lá, com a licença deles. O motor é o [neutrino2-rtx30](https://github.com/douglasvervloet/neutrino2-rtx30), feito sobre o de [Jan Bures](https://github.com/jan-bures/neutrino2-pascal) e o de [Michionlion](https://github.com/Michionlion/neutrino2-pascal). A janela usa [Avalonia](https://github.com/AvaloniaUI/Avalonia), [SkiaSharp e HarfBuzzSharp](https://github.com/mono/SkiaSharp) (MIT), [ANGLE](https://github.com/google/angle) (BSD) e [.NET](https://github.com/dotnet/runtime) (MIT). Este projeto não é oficial da Fermion.
