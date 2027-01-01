# Neutrino Desktop

Janela para conversar com o Neutrino-2 no próprio computador, no Windows e no Linux. Liga o modelo sozinha ao enviar a primeira mensagem e o desliga ao fechar.

- **Motores**: clique no estado, no pé da barra lateral, para trocar. A lista fica no `neutrino.json`.
- **Download**: no mesmo menu, baixa o motor (GitHub) e o modelo (Hugging Face) quando faltam ou quando sai versão nova. Só com o seu clique; o arquivo é conferido antes de usar e um download interrompido continua de onde parou.
- **Atualizações**: o sino mostra quando sai versão nova do modelo ou dos motores.
- **Privacidade**: as conversas ficam na pasta `conversas`. A internet só é usada para ver as versões (GitHub, PyPI e Hugging Face).

## Gerar

Precisa do .NET 10.

```powershell
pwsh ferramentas\publicar.ps1 -Destino D:\IA\Aplicativo
```

O `neutrino.json`, ao lado do executável, guarda os motores e os componentes (veja `neutrino.exemplo.json`). Nos caminhos valem `{pasta}`, `{modelo}`, `{porta}` e `{contexto}`.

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
| `Baixador.cs` | Baixa o motor e o modelo e confere o SHA-256 |
| `Atualizacoes.cs` | Compara as versões instaladas com as publicadas |
| `Configuracao.cs` | O `neutrino.json` |
| `tela.html` | A tela inteira |
| `ferramentas/montar-appimage.sh` | Monta o pacote do Linux |
| `ferramentas/icone.ps1` | Desenha o ícone |
