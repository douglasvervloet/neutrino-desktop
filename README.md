# Neutrino Desktop

Janela para conversar com o Neutrino-2 no próprio computador, no Windows e no Linux. Liga o modelo sozinha ao enviar a primeira mensagem e o desliga ao fechar.

- **Motores**: clique no estado, no pé da barra lateral, para trocar. A lista fica no `neutrino.json`.
- **Iniciar e Parar**: carregam o modelo na placa e liberam a memória dela.
- **Notificação**: avisa quando a resposta fica pronta e a janela não está na frente.
- **Download**: no mesmo menu, baixa o motor (GitHub) e o modelo (Hugging Face) quando faltam ou quando sai versão nova. Só com o seu clique; o arquivo é conferido antes de usar e um download interrompido continua de onde parou.
- **Atualizações**: o sino mostra quando sai versão nova do modelo ou dos motores.
- **Privacidade**: as conversas ficam na pasta `conversas`. A internet só é usada para ver as versões e para baixar o motor e o modelo (GitHub, PyPI e Hugging Face).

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
| `Notificacao.cs` | A notificação do sistema |
| `Baixador.cs` | Baixa o motor e o modelo e confere o SHA-256 |
| `Atualizacoes.cs` | Compara as versões instaladas com as publicadas |
| `Configuracao.cs` | O `neutrino.json` |
| `tela.html` | A tela inteira |
| `ferramentas/montar-appimage.sh` | Monta o pacote do Linux |
| `ferramentas/icone.ps1` | Desenha o ícone |

## De quem é cada parte

O modelo é da [Fermion Research](https://huggingface.co/FermionResearch/Neutrino-2) e vem direto de lá, com a licença deles. O motor é o [neutrino2-rtx30](https://github.com/douglasvervloet/neutrino2-rtx30), feito sobre o de [Jan Bures](https://github.com/jan-bures/neutrino2-pascal) e o de [Michionlion](https://github.com/Michionlion/neutrino2-pascal). A janela usa [Avalonia](https://github.com/AvaloniaUI/Avalonia), [SkiaSharp e HarfBuzzSharp](https://github.com/mono/SkiaSharp) (MIT), [ANGLE](https://github.com/google/angle) (BSD) e [.NET](https://github.com/dotnet/runtime) (MIT). Este projeto não é oficial da Fermion.
