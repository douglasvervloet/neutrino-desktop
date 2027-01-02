// A tela em inglês e espanhol. O programa escreve em português, e aqui cada texto é trocado ao aparecer.
// Ficam como estão as conversas, o código, os nomes de arquivo e o que vai para o modelo. Um texto sem tradução aparece em português.

const TEXTOS = {
  // barra lateral
  'Recolher': ['Collapse', 'Contraer'], 'Recolher a barra lateral': ['Collapse the sidebar', 'Contraer la barra lateral'], 'Abrir a barra lateral': ['Open the sidebar', 'Abrir la barra lateral'],
  'Nova conversa': ['New chat', 'Nuevo chat'], 'Buscar': ['Search', 'Buscar'], 'Buscar conversas': ['Search chats', 'Buscar chats'], 'Conversas': ['Chats', 'Chats'],
  'Hoje': ['Today', 'Hoy'], 'Ontem': ['Yesterday', 'Ayer'], 'Últimos 7 dias': ['Last 7 days', 'Últimos 7 días'], 'Últimos 30 dias': ['Last 30 days', 'Últimos 30 días'], 'Mais antigas': ['Older', 'Más antiguos'],
  'Nada encontrado': ['Nothing found', 'Sin resultados'], 'Nenhuma conversa': ['No chats', 'Ningún chat'], 'Opções': ['Options', 'Opciones'],
  'Renomear': ['Rename', 'Renombrar'], 'Nome da conversa': ['Chat name', 'Nombre del chat'], 'Exportar': ['Export', 'Exportar'], 'Apagar': ['Delete', 'Eliminar'], 'Apagar de vez': ['Delete for good', 'Eliminar definitivamente'], 'Manter': ['Keep', 'Conservar'],
  'Placa de vídeo': ['Graphics card', 'Tarjeta gráfica'], 'Iniciar': ['Start', 'Iniciar'], 'Carregar na placa': ['Load on the card', 'Cargar en la tarjeta'], 'Parar': ['Stop', 'Detener'], 'Liberar a placa': ['Free the card', 'Liberar la tarjeta'],
  'Continuar': ['Continue', 'Continuar'], 'Continuar sem esperar': ['Continue without waiting', 'Continuar sin esperar'], 'Motor': ['Engine', 'Motor'],
  'Desligado': ['Off', 'Apagado'], 'Ligando…': ['Starting…', 'Iniciando…'], 'Pronto': ['Ready', 'Listo'], 'Placa ocupada': ['Card busy', 'Tarjeta ocupada'], 'Sem conexão': ['Disconnected', 'Sin conexión'], 'Resfriando': ['Cooling down', 'Enfriando'],
  'Volta aos 78 °C': ['Resumes at 78 °C', 'Vuelve a los 78 °C'], 'Abra o DevJR de novo': ['Open DevJR again', 'Abre DevJR de nuevo'],
  'Notificações': ['Notifications', 'Notificaciones'], 'Nada novo': ['Nothing new', 'Nada nuevo'], 'Diagnóstico': ['Diagnostics', 'Diagnóstico'], 'Baixar': ['Download', 'Descargar'],
  'Feito para placas RTX 30. O mais rápido nelas, lê fotos e ajusta a memória': ['Made for RTX 30 cards. The fastest on them, reads photos and adjusts memory', 'Hecho para tarjetas RTX 30. El más rápido en ellas, lee fotos y ajusta la memoria'],
  'O programa original dos criadores do Neutrino. Serve de reserva, sem fotos': ['The original program by the makers of Neutrino. A fallback, without photos', 'El programa original de los creadores de Neutrino. Sirve de reserva, sin fotos'],
  'A placa, as versões e o que houve de errado, sem as suas conversas': ['The card, the versions and what went wrong, without your chats', 'La tarjeta, las versiones y lo que falló, sin tus conversaciones'],
  'Atualizações': ['Updates', 'Actualizaciones'], 'atualizar agora': ['update now', 'actualizar ahora'], 'versão nova': ['new version', 'versión nueva'], 'em dia': ['up to date', 'al día'], 'não conferido': ['not checked', 'sin comprobar'], 'Verificar agora': ['Check now', 'Comprobar ahora'],
  'Instruções': ['Instructions', 'Instrucciones'], 'Instruções para toda conversa': ['Instructions for every chat', 'Instrucciones para todos los chats'],
  'Copiar diagnóstico': ['Copy diagnostics', 'Copiar diagnóstico'], 'Cancelar o download': ['Cancel the download', 'Cancelar la descarga'],
  'Baixar o motor': ['Download the engine', 'Descargar el motor'], 'Atualizar o motor': ['Update the engine', 'Actualizar el motor'], 'Baixar o modelo': ['Download the model', 'Descargar el modelo'], 'Baixar o leitor de fotos': ['Download the photo reader', 'Descargar el lector de fotos'],
  'Leitor de fotos': ['Photo reader', 'Lector de fotos'], 'Aplicativo': ['App', 'Aplicación'], 'Modelo': ['Model', 'Modelo'], 'começando': ['starting', 'empezando'],

  // caixa de escrever
  'Bom dia': ['Good morning', 'Buenos días'], 'Boa tarde': ['Good afternoon', 'Buenas tardes'], 'Boa noite': ['Good evening', 'Buenas noches'],
  'Como posso ajudar?': ['How can I help?', '¿En qué puedo ayudar?'], 'Responder…': ['Reply…', 'Responder…'], 'Mensagem': ['Message', 'Mensaje'], 'Enviar': ['Send', 'Enviar'], 'Deixar na fila': ['Add to the queue', 'Dejar en la cola'], 'Deixar na fila (Ctrl+Enter)': ['Add to the queue (Ctrl+Enter)', 'Dejar en la cola (Ctrl+Enter)'],
  'Orientar o trabalho': ['Guide the work', 'Orientar el trabajo'], 'Seguir a fila': ['Resume the queue', 'Seguir la cola'], 'Tirar': ['Remove', 'Quitar'], 'Ir ao fim': ['Go to the end', 'Ir al final'],
  'Anexar arquivo': ['Attach a file', 'Adjuntar archivo'], 'Anexar arquivo, PDF, Office ou foto': ['Attach a file, PDF, Office document or photo', 'Adjuntar archivo, PDF, Office o foto'], 'Pesquisar na internet': ['Search the web', 'Buscar en internet'],
  'Raciocínio': ['Reasoning', 'Razonamiento'], 'Baixo': ['Low', 'Bajo'], 'Médio': ['Medium', 'Medio'], 'Alto': ['High', 'Alto'], 'baixo': ['Low', 'bajo'], 'médio': ['Medium', 'medio'], 'alto': ['High', 'alto'],
  'Uso da conversa': ['Chat usage', 'Uso del chat'], 'Compactar': ['Compact', 'Compactar'], 'Compactando a conversa…': ['Compacting the chat…', 'Compactando el chat…'], 'Resumida até aqui': ['Summarized up to here', 'Resumido hasta aquí'],

  // pasta
  'Programar numa pasta': ['Code in a folder', 'Programar en una carpeta'], 'Escolher pasta': ['Choose a folder', 'Elegir carpeta'], 'Tirar a pasta': ['Remove the folder', 'Quitar la carpeta'], 'Opções da pasta': ['Folder options', 'Opciones de la carpeta'],
  'Rodar ao terminar': ['Run when finished', 'Ejecutar al terminar'], 'Abrir e testar o programa ao terminar': ['Open and test the program when finished', 'Abrir y probar el programa al terminar'], 'Conferir': ['Check', 'Comprobar'], 'Abrir': ['Open', 'Abrir'],
  'Editar arquivos': ['Edit files', 'Editar archivos'], 'Mudar o comando': ['Change the command', 'Cambiar el comando'], 'Comando que confere': ['Command that checks', 'Comando que comprueba'], 'Regras da pasta': ['Folder rules', 'Reglas de la carpeta'],
  'Baixar do GitHub': ['Download from GitHub', 'Descargar de GitHub'], 'Enviar ao GitHub': ['Send to GitHub', 'Enviar a GitHub'], 'Endereço no GitHub': ['GitHub address', 'Dirección en GitHub'], 'Baixar': ['Download', 'Descargar'],
  'Baixando do GitHub…': ['Downloading from GitHub…', 'Descargando de GitHub…'], 'Vendo o que falta no GitHub…': ['Checking what GitHub is missing…', 'Viendo qué falta en GitHub…'], 'Enviando ao GitHub…': ['Sending to GitHub…', 'Enviando a GitHub…'], 'Enviado ao GitHub.': ['Sent to GitHub.', 'Enviado a GitHub.'],
  'Ramo': ['Branch', 'Rama'], 'O nome do ramo no GitHub; o principal não muda': ['The branch name on GitHub; the main one does not change', 'El nombre de la rama en GitHub; la principal no cambia'], 'público': ['public', 'público'], 'Gravações': ['Commits', 'Commits'],
  'Abrir pedido de mudança': ['Open a pull request', 'Abrir un pull request'], 'Abre a página do GitHub preenchida; você confirma lá': ['Opens the filled-in GitHub page; you confirm there', 'Abre la página de GitHub rellenada; confirmas allí'],
  'Escreva o endereço do GitHub, como dono/projeto': ['Write the GitHub address, like owner/project', 'Escribe la dirección de GitHub, como dueño/proyecto'], 'Já existe uma pasta com esse nome ali': ['There is already a folder with that name there', 'Ya existe una carpeta con ese nombre allí'],
  'Nada gravado no Git ainda. Ligue Gravar no Git nas opções da pasta': ['Nothing committed to Git yet. Turn on Commit to Git in the folder options', 'Nada guardado en Git todavía. Activa Guardar en Git en las opciones de la carpeta'], 'O Git desta pasta está ligado a outro site': ['The Git of this folder is linked to another site', 'El Git de esta carpeta está ligado a otro sitio'],
  'O projeto do GitHub não tem nada em comum com esta pasta': ['The GitHub project has nothing in common with this folder', 'El proyecto de GitHub no tiene nada en común con esta carpeta'], 'O GitHub já tem tudo o que foi gravado no Git': ['GitHub already has everything committed to Git', 'GitHub ya tiene todo lo guardado en Git'],
  'Esse nome de ramo não pode ser usado': ['That branch name cannot be used', 'Ese nombre de rama no se puede usar'], 'O endereço do GitHub desta pasta mudou. Abra de novo': ['The GitHub address of this folder changed. Open it again', 'La dirección de GitHub de esta carpeta cambió. Ábrelo de nuevo'], 'Esse é o ramo principal. Escolha outro nome': ['That is the main branch. Choose another name', 'Esa es la rama principal. Elige otro nombre'],
  'O GitHub não aceitou a conta do Git deste computador': ['GitHub did not accept the Git account of this computer', 'GitHub no aceptó la cuenta de Git de este equipo'], 'Esse projeto não existe no GitHub ou a conta não tem acesso': ['That project does not exist on GitHub or the account has no access', 'Ese proyecto no existe en GitHub o la cuenta no tiene acceso'], 'Sem internet': ['No internet', 'Sin internet'],
  'Esse ramo já existe no GitHub com outro trabalho. Escolha outro nome': ['That branch already exists on GitHub with other work. Choose another name', 'Esa rama ya existe en GitHub con otro trabajo. Elige otro nombre'], 'O GitHub recusou o envio pelas regras do projeto': ['GitHub refused it because of the project rules', 'GitHub rechazó el envío por las reglas del proyecto'],
  'Ver o plano antes': ['See the plan first', 'Ver el plan antes'], 'Gravar no Git': ['Commit to Git', 'Guardar en Git'], 'Plano': ['Plan', 'Plan'], 'Começar': ['Start', 'Empezar'], 'Veja o plano': ['See the plan', 'Mira el plan'],

  // resposta
  'Copiar': ['Copy', 'Copiar'], 'Editar': ['Edit', 'Editar'], 'Refazer': ['Redo', 'Rehacer'], 'texto': ['text', 'texto'], 'Pensando…': ['Thinking…', 'Pensando…'], 'Ligando o DevJR…': ['Starting DevJR…', 'Iniciando DevJR…'],
  'Resfriando a placa…': ['Cooling the card…', 'Enfriando la tarjeta…'], 'Resumindo a conversa…': ['Summarizing the chat…', 'Resumiendo el chat…'],
  'Pediu ajuda ao': ['Asked for help from', 'Pidió ayuda a'], 'Você disse:': ['You said:', 'Dijiste:'], 'Gravou no Git:': ['Committed to Git:', 'Guardó en Git:'], 'Viu o modelo de tela:': ['Read the screen template:', 'Vio el modelo de pantalla:'],
  'Planejou': ['Planned', 'Planificó'], 'Revisou': ['Reviewed', 'Revisó'], 'Conferiu o item:': ['Checked the item:', 'Comprobó el punto:'], 'Etapa': ['Step', 'Etapa'], 'Anotou:': ['Noted:', 'Anotó:'], 'Anotou a lição:': ['Noted the lesson:', 'Anotó la lección:'],
  'Abriu': ['Opened', 'Abrió'], 'Testou': ['Tested', 'Probó'], 'Rodou': ['Ran', 'Ejecutó'], 'Chamou': ['Called', 'Llamó a'], 'Não abriu:': ['Did not open:', 'No se abrió:'], 'Leu o guia:': ['Read the guide:', 'Leyó la guía:'], 'Usou': ['Used', 'Usó'], 'Voltou': ['Went back', 'Volvió'], 'Consultou': ['Looked up', 'Consultó'], 'Pesquisou': ['Searched the web for', 'Buscó en internet'],
  'Procurou': ['Searched for', 'Buscó'], 'Listou': ['Listed', 'Listó'], 'Leu': ['Read', 'Leyó'], 'Gravou': ['Wrote', 'Escribió'], 'Apagou': ['Deleted', 'Borró'], 'Mudou': ['Changed', 'Cambió'], 'Conferiu': ['Checked', 'Comprobó'], ': passou': [': passed', ': pasó'], ': falhou': [': failed', ': falló'],
  'Ver mudanças': ['See changes', 'Ver cambios'], 'Desfazer': ['Undo', 'Deshacer'], 'Desfeito': ['Undone', 'Deshecho'], '(novo)': ['(new)', '(nuevo)'],
  'conferência passou': ['check passed', 'la comprobación pasó'], 'conferência falhou': ['check failed', 'la comprobación falló'], 'teste passou': ['test passed', 'la prueba pasó'], 'teste falhou': ['test failed', 'la prueba falló'],
  'programa rodou certo': ['program ran correctly', 'el programa funcionó bien'], 'script não provado': ['script not proven', 'script sin probar'], 'programa rodou errado': ['program ran wrong', 'el programa funcionó mal'], 'telas passaram': ['screens passed', 'las pantallas pasaron'], 'telas falharam': ['screens failed', 'las pantallas fallaron'],
  'Apontar um defeito': ['Point out a defect', 'Señalar un defecto'], 'Foto da tela': ['Screenshot', 'Foto de la pantalla'], 'Clique no defeito': ['Click the defect', 'Haz clic en el defecto'], 'O que está errado': ['What is wrong', 'Qué está mal'], 'O que está errado?': ['What is wrong?', '¿Qué está mal?'],

  // prévia e editor
  'Prévia': ['Preview', 'Vista previa'], 'Recomeçar': ['Restart', 'Reiniciar'], 'Recomeçar a prévia': ['Restart the preview', 'Reiniciar la vista previa'], 'Fechar': ['Close', 'Cerrar'], 'Fechar a prévia': ['Close the preview', 'Cerrar la vista previa'], 'Fechar o editor': ['Close the editor', 'Cerrar el editor'],
  'Trocar de arquivo': ['Switch file', 'Cambiar de archivo'], 'Pedir uma mudança no trecho': ['Ask for a change in this part', 'Pedir un cambio en este fragmento'], 'Pedir uma mudança no trecho selecionado': ['Ask for a change in the selected part', 'Pedir un cambio en el fragmento seleccionado'],
  'Abrir no VS Code': ['Open in VS Code', 'Abrir en VS Code'], 'Salvar': ['Save', 'Guardar'], 'Salvar (Ctrl+S)': ['Save (Ctrl+S)', 'Guardar (Ctrl+S)'], 'Descartar': ['Discard', 'Descartar'], 'Cancelar': ['Cancel', 'Cancelar'],
  'Arquivo': ['File', 'Archivo'], 'Arquivos': ['Files', 'Archivos'], 'Procurar arquivo': ['Find a file', 'Buscar archivo'], 'Código': ['Code', 'Código'],

  // configurações
  'Configurações': ['Settings', 'Configuración'], 'Configurações (Ctrl+,)': ['Settings (Ctrl+,)', 'Configuración (Ctrl+,)'], 'Geral': ['General', 'General'], 'Internet': ['Web', 'Internet'], 'Programar': ['Coding', 'Programar'], 'IAs': ['AIs', 'IAs'], 'Outras IAs': ['Other AIs', 'Otras IAs'],
  'Idioma': ['Language', 'Idioma'], 'A língua da tela e das respostas': ['The language of the screen and the answers', 'El idioma de la pantalla y de las respuestas'],
  'Sistema': ['System', 'Sistema'], 'Tema': ['Theme', 'Tema'], 'Claro': ['Light', 'Claro'], 'Escuro': ['Dark', 'Oscuro'], 'As cores claras ou escuras da janela': ['Light or dark window colors', 'Los colores claros u oscuros de la ventana'],
  'Tamanho da tela': ['Screen size', 'Tamaño de la pantalla'],
  'Aumenta ou diminui letras, botões e espaços. Também com Ctrl + e Ctrl −; Ctrl 0 volta a 100%': ['Makes letters, buttons and spacing larger or smaller. Also with Ctrl + and Ctrl −; Ctrl 0 goes back to 100%', 'Agranda o reduce letras, botones y espacios. También con Ctrl + y Ctrl −; Ctrl 0 vuelve al 100%'],
  'Memória da placa': ['Card memory', 'Memoria de la tarjeta'], 'Automático': ['Automatic', 'Automático'], 'Velocidade': ['Speed', 'Velocidad'], 'Contexto': ['Context', 'Contexto'], 'Tokens escritos por segundo': ['Tokens written per second', 'Tokens escritos por segundo'],
  'Velocidade: escreve mais rápido. Contexto: lembra conversas maiores. Automático: muda quando a conversa cresce': ['Speed: writes faster. Context: remembers longer chats. Automatic: switches when the chat grows', 'Velocidad: escribe más rápido. Contexto: recuerda chats más largos. Automático: cambia cuando el chat crece'],
  'Vamos preparar o DevJR': ['Let\'s set up DevJR', 'Vamos a preparar el DevJR'],
  'Preparar o DevJR': ['Set up DevJR', 'Preparar el DevJR'],
  'Baixar tudo': ['Download everything', 'Descargar todo'],
  'Mudar a pasta': ['Change folder', 'Cambiar la carpeta'],
  'Se você já tem o modelo, escolha a pasta dele': ['If you already have the model, choose its folder', 'Si ya tienes el modelo, elige su carpeta'],
  'Conferindo': ['Checking', 'Comprobando'],
  'Tudo pronto. Pode perguntar.': ['All set. Ask away.', 'Todo listo. Ya puedes preguntar.'],
  'Sem internet. Continua sozinho quando ela voltar.': ['No internet. It continues by itself when it is back.', 'Sin internet. Continúa solo cuando vuelva.'],
  'Falta espaço no disco. Escolha outra pasta.': ['Not enough disk space. Choose another folder.', 'Falta espacio en el disco. Elige otra carpeta.'],
  'Não achei uma placa NVIDIA. O Neutrino precisa de uma RTX 30 com 6 GB ou mais.': ['No NVIDIA card found. Neutrino needs an RTX 30 with 6 GB or more.', 'No encontré una tarjeta NVIDIA. Neutrino necesita una RTX 30 con 6 GB o más.'],
  'Esta placa não serve: o Neutrino precisa de uma RTX 30 ou mais nova.': ['This card does not work: Neutrino needs an RTX 30 or newer.', 'Esta tarjeta no sirve: Neutrino necesita una RTX 30 o más nueva.'],
  'Esta placa tem pouca memória: o Neutrino precisa de 6 GB.': ['This card has too little memory: Neutrino needs 6 GB.', 'Esta tarjeta tiene poca memoria: Neutrino necesita 6 GB.'],
  'A internet caiu. O que já veio está guardado: continue quando ela voltar': ['The internet went down. What has arrived is saved: continue when it is back', 'Se cayó internet. Lo que llegó está guardado: continúa cuando vuelva'],
  'Espere o download terminar': ['Wait for the download to finish', 'Espera a que termine la descarga'],
  'Pasta do modelo': ['Model folder', 'Carpeta del modelo'],
  'Mudar': ['Change', 'Cambiar'],
  'Sem internet. O que já veio está guardado: continue quando ela voltar': ['No internet. What has arrived is saved: continue when it is back', 'Sin internet. Lo que llegó está guardado: continúa cuando vuelva'],
  'Baixar o modelo auxiliar': ['Download the helper model', 'Descargar el modelo auxiliar'], 'Modelo auxiliar': ['Helper model', 'Modelo auxiliar'],
  'Compactar a conversa sozinho': ['Compact the chat automatically', 'Compactar el chat automáticamente'],
  'Aos 70% do que cabe, o começo da conversa vira um resumo, e ela continua sem recomeçar': ['At 70% of what fits, the start of the chat becomes a summary, and it goes on without restarting', 'Al 70% de lo que cabe, el comienzo del chat se vuelve un resumen, y sigue sin reiniciarse'],
  'Avisar quando terminar': ['Notify when finished', 'Avisar al terminar'],
  'Mostra uma notificação quando a resposta fica pronta e a janela não está na frente': ['Shows a notification when the answer is ready and the window is not in front', 'Muestra una notificación cuando la respuesta está lista y la ventana no está al frente'],
  'passou': ['passed', 'pasó'], 'Versão nova': ['New version', 'Versión nueva'], 'Agora não': ['Not now', 'Ahora no'], 'Atualizar': ['Update', 'Actualizar'], 'Avisar de versão nova ao abrir': ['Tell me about new versions on start', 'Avisar de versión nueva al abrir'],
  'Se saiu versão nova do aplicativo ou do motor, pergunta se pode atualizar': ['If there is a new version of the app or the engine, asks whether to update', 'Si hay una versión nueva de la aplicación o del motor, pregunta si puede actualizar'],
  'Modo silencioso': ['Quiet mode', 'Modo silencioso'],
  'A placa esquenta menos e escreve um pouco mais devagar. Vale para todos os programas, até você fechar o DevJR. O sistema pede permissão': ['The card runs cooler and writes a little slower. It applies to every program until you close DevJR. The system asks for permission', 'La tarjeta se calienta menos y escribe un poco más despacio. Vale para todos los programas hasta que cierres DevJR. El sistema pide permiso'],
  'O modo silencioso precisa da permissão de administrador': ['Quiet mode needs administrator permission', 'El modo silencioso necesita permiso de administrador'],
  'A placa não deixa mudar o relógio': ['The card does not allow changing the clock', 'La tarjeta no permite cambiar el reloj'],
  'A placa não informa o relógio': ['The card does not report its clock', 'La tarjeta no informa su reloj'],
  'A placa não voltou ao normal: reinicie o computador': ['The card did not return to normal: restart the computer', 'La tarjeta no volvió a la normalidad: reinicia el ordenador'],
  'Pausar com a placa quente': ['Pause when the card is hot', 'Pausar con la tarjeta caliente'],
  'Com 87 °C por 30 segundos, o motor para; aos 78 °C, continua de onde estava': ['At 87 °C for 30 seconds the engine stops; at 78 °C it continues where it was', 'Con 87 °C durante 30 segundos, el motor se detiene; a los 78 °C, sigue donde estaba'],
  'Mostra o botão do globo. Com ele ligado numa conversa, o modelo pesquisa e lê páginas': ['Shows the globe button. When it is on in a chat, the model searches and reads pages', 'Muestra el botón del globo. Activado en un chat, el modelo busca y lee páginas'],
  'Pesquisar erros repetidos': ['Look up repeated errors', 'Buscar errores repetidos'],
  'Se o mesmo erro aparece duas vezes, mostra o texto e pergunta se pode pesquisá-lo nos sites confiáveis': ['If the same error shows up twice, shows the text and asks to look it up on the trusted sites', 'Si el mismo error aparece dos veces, muestra el texto y pregunta si puede buscarlo en los sitios de confianza'],
  'Dividir em etapas': ['Split into steps', 'Dividir en etapas'], 'Um pedido grande vira uma lista de itens e até 8 etapas, feitas e conferidas uma por vez': ['A big request becomes a list of items and up to 8 steps, done and checked one at a time', 'Un pedido grande se vuelve una lista de puntos y hasta 8 etapas, hechas y comprobadas una por una'],
  'Corrigir erros sozinho': ['Fix errors automatically', 'Corregir errores automáticamente'], 'Roda o comando da pasta e conserta os erros, até 10 tentativas. Desligado, só mostra o erro': ['Runs the folder command and fixes the errors, up to 10 attempts. When off, only shows the error', 'Ejecuta el comando de la carpeta y corrige los errores, hasta 10 intentos. Apagado, solo muestra el error'],
  'Testar o programa': ['Test the program', 'Probar el programa'], 'Com a opção Abrir da pasta, prova o código num teste curto ou roda o programa de console': ['With the folder option Open, tries the code in a short test or runs the console program', 'Con la opción Abrir de la carpeta, prueba el código en un test corto o ejecuta el programa de consola'],
  'Usar as telas': ['Use the screens', 'Usar las pantallas'], 'Com a opção Abrir da pasta, preenche, clica e confere o resultado numa cópia com dados vazios': ['With the folder option Open, fills in, clicks and checks the result in a copy with no data', 'Con la opción Abrir de la carpeta, rellena, hace clic y comprueba el resultado en una copia sin datos'],
  'Olhar as fotos das telas': ['Look at the screenshots', 'Mirar las fotos de las pantallas'], 'Com o leitor de fotos, o modelo procura defeitos nas telas do programa': ['With the photo reader, the model looks for defects in the program screens', 'Con el lector de fotos, el modelo busca defectos en las pantallas del programa'],
  'Revisar item por item': ['Review item by item', 'Revisar punto por punto'], 'No fim das etapas, confere cada item do pedido no código, e o que faltar volta para ser feito': ['After the steps, checks every requested item in the code, and whatever is missing gets done', 'Al final de las etapas, comprueba cada punto del pedido en el código, y lo que falte se hace'],
  'Aprender com os erros': ['Learn from mistakes', 'Aprender de los errores'], 'Guarda uma regra curta de cada erro consertado e a usa nos próximos pedidos': ['Keeps a short rule for each fixed error and uses it in the next requests', 'Guarda una regla corta de cada error corregido y la usa en los próximos pedidos'],
  'Sites confiáveis': ['Trusted sites', 'Sitios de confianza'], 'Os únicos sites lidos ao pesquisar um erro': ['The only sites read when looking up an error', 'Los únicos sitios que se leen al buscar un error'], 'Sites confiáveis, um por linha': ['Trusted sites, one per line', 'Sitios de confianza, uno por línea'],
  'Lições': ['Lessons', 'Lecciones'], 'Corrigir, apagar ou mudar o peso de cada regra aprendida': ['Edit, delete or change the weight of each learned rule', 'Corregir, borrar o cambiar el peso de cada regla aprendida'], 'Lições, uma por linha: peso tipo: regra (peso 0 desliga)': ['Lessons, one per line: weight type: rule (weight 0 turns it off)', 'Lecciones, una por línea: peso tipo: regla (peso 0 la desactiva)'],
  'Pedir ajuda a': ['Ask for help from', 'Pedir ayuda a'], 'Nenhuma': ['None', 'Ninguna'], 'Se o mesmo erro volta 3 vezes, mostra a pergunta e só envia com o seu sim': ['If the same error comes back 3 times, shows the question and only sends it if you say yes', 'Si el mismo error vuelve 3 veces, muestra la pregunta y solo la envía si dices que sí'],
  'Ligação': ['Connection', 'Conexión'], 'Programa': ['Program', 'Programa'], 'Chave': ['Key', 'Clave'], 'Programa: usa a conta do que já está instalado. Chave: usa a API sem instalar nada e é cobrada por uso': ['Program: uses the account of what is already installed. Key: uses the API with nothing to install and is billed by use', 'Programa: usa la cuenta de lo que ya está instalado. Clave: usa la API sin instalar nada y se cobra por uso'],
  'Onde está o programa desta IA': ['Where the program of this AI is', 'Dónde está el programa de esta IA'], 'Localizar': ['Locate', 'Localizar'], 'Não instalado': ['Not installed', 'No instalado'], 'Arquivo do programa': ['Program file', 'Archivo del programa'],
  'Fica só neste computador, fora do neutrino.json': ['Stays only on this computer, outside neutrino.json', 'Queda solo en este equipo, fuera de neutrino.json'], 'O nome do modelo na API. Vazio volta ao de costume': ['The model name in the API. Empty goes back to the usual one', 'El nombre del modelo en la API. Vacío vuelve al habitual'],
  'Guardada': ['Saved', 'Guardada'], 'Cole aqui': ['Paste here', 'Pega aquí'], 'Testar': ['Test', 'Probar'], 'Envia uma frase curta para ver se responde': ['Sends a short sentence to see if it answers', 'Envía una frase corta para ver si responde'], 'Esperando…': ['Waiting…', 'Esperando…'],

  // perguntas no meio do trabalho
  'Posso pesquisar um erro?': ['May I look up an error?', '¿Puedo buscar un error?'], 'Pesquisar este erro nos sites confiáveis?': ['Look up this error on the trusted sites?', '¿Buscar este error en los sitios de confianza?'], 'Pesquisar': ['Look up', 'Buscar'], 'Posso pedir ajuda?': ['May I ask for help?', '¿Puedo pedir ayuda?'],
  'Erro:': ['Error:', 'Error:'], 'O que já foi tentado:': ['What was already tried:', 'Lo que ya se intentó:'],

  // recados
  'Espere a resposta terminar.': ['Wait for the answer to finish.', 'Espera a que termine la respuesta.'], 'O DevJR não respondeu.': ['DevJR did not answer.', 'DevJR no respondió.'], 'O DevJR não ligou.': ['DevJR did not start.', 'DevJR no se inició.'], 'O DevJR está desligado': ['DevJR is off', 'DevJR está apagado'],
  'Sem conexão com o DevJR.': ['No connection to DevJR.', 'Sin conexión con DevJR.'], 'A conversa não foi salva.': ['The chat was not saved.', 'El chat no se guardó.'], 'As instruções não foram salvas.': ['The instructions were not saved.', 'Las instrucciones no se guardaron.'], 'Não foi possível exportar.': ['Could not export.', 'No se pudo exportar.'],
  'Não foi possível copiar.': ['Could not copy.', 'No se pudo copiar.'], 'Não foi possível ler as conversas.': ['Could not read the chats.', 'No se pudieron leer los chats.'], 'Diagnóstico copiado.': ['Diagnostics copied.', 'Diagnóstico copiado.'],
  'A conversa ficou longa demais. Comece outra.': ['The chat got too long. Start another one.', 'El chat quedó demasiado largo. Empieza otro.'], 'O modelo não escreveu o resumo.': ['The model did not write the summary.', 'El modelo no escribió el resumen.'],
  'Com uma pasta aberta, a internet fica desligada.': ['With a folder open, web search stays off.', 'Con una carpeta abierta, internet queda desactivado.'], 'Editando: a conversa recomeça desta pergunta. Esc cancela.': ['Editing: the chat restarts from this question. Esc cancels.', 'Editando: el chat se reinicia desde esta pregunta. Esc cancela.'],
  'Todas as mudanças já foram mantidas.': ['All changes were already kept.', 'Todos los cambios ya se conservaron.'], 'Selecione o trecho antes.': ['Select the part first.', 'Selecciona antes el fragmento.'], 'O arquivo é de outra pasta.': ['The file is from another folder.', 'El archivo es de otra carpeta.'], 'Salve ou feche o arquivo de antes.': ['Save or close the previous file.', 'Guarda o cierra el archivo anterior.'],
  'O plano precisa de uma etapa, como "1. Dados", com itens começando por "-".': ['The plan needs a step, like "1. Data", with items starting with "-".', 'El plan necesita una etapa, como "1. Datos", con puntos que empiecen por "-".'],
  'O trabalho não começou.': ['The work did not start.', 'El trabajo no empezó.'], 'Nada foi gravado.': ['Nothing was written.', 'No se guardó nada.'], 'Ficou repetindo o mesmo texto.': ['It kept repeating the same text.', 'Se quedó repitiendo el mismo texto.'], 'Parou de repetir o texto:': ['Stopped repeating the text:', 'Dejó de repetir el texto:'], 'Parei aqui: o texto estava se repetindo.': ['I stopped here: the text was repeating.', 'Me detuve aquí: el texto se repetía.'], 'Consertou muitas vezes sem avançar.': ['It fixed things many times without making progress.', 'Corrigió muchas veces sin avanzar.'], 'Ficou lendo e testando sem mudar nada.': ['It kept reading and testing without changing anything.', 'Se quedó leyendo y probando sin cambiar nada.'], 'Parou sem conseguir corrigir o erro.': ['Stopped without fixing the error.', 'Se detuvo sin corregir el error.'],
  'Terminou com erro. Veja o último passo.': ['Finished with an error. See the last step.', 'Terminó con error. Mira el último paso.'], 'O último teste de uso falhou. Confira antes de usar.': ['The last usage test failed. Check before using.', 'La última prueba de uso falló. Comprueba antes de usar.'], 'O último uso das telas falhou. Confira antes de usar.': ['The last use of the screens failed. Check before using.', 'El último uso de las pantallas falló. Comprueba antes de usar.'],
  'O trabalho passou de 1 hora e meia e parou entre duas etapas. Escreva "continue" para seguir.': ['The work went over an hour and a half and stopped between two steps. Write "continue" to go on.', 'El trabajo pasó de una hora y media y se detuvo entre dos etapas. Escribe "continue" para seguir.'],
  'A resposta ficou comprida demais. Peça uma parte de cada vez.': ['The answer got too long. Ask for one part at a time.', 'La respuesta quedó demasiado larga. Pide una parte a la vez.'], 'Passos demais. Peça uma parte de cada vez.': ['Too many steps. Ask for one part at a time.', 'Demasiados pasos. Pide una parte a la vez.'],
  'grande demais.': ['too big.', 'demasiado grande.'], 'só fotos, PDF, documentos do Office e arquivos de texto.': ['only photos, PDFs, Office documents and text files.', 'solo fotos, PDF, documentos de Office y archivos de texto.'], 'a foto não abriu.': ['the photo did not open.', 'la foto no se abrió.'], 'o documento não abriu (pode estar estragado).': ['the document did not open (it may be damaged).', 'el documento no se abrió (puede estar dañado).'],
  'o documento não tem texto para ler.': ['the document has no text to read.', 'el documento no tiene texto para leer.'], 'o documento tem senha ou é do formato antigo do Office. Salve como .docx, .xlsx ou .pptx, sem senha.': ['the document has a password or is in the old Office format. Save it as .docx, .xlsx or .pptx, without a password.', 'el documento tiene contraseña o es del formato antiguo de Office. Guárdalo como .docx, .xlsx o .pptx, sin contraseña.'],
  'falta o leitor de fotos. Baixe em Configurações, Motor.': ['the photo reader is missing. Download it in Settings, Engine.', 'falta el lector de fotos. Descárgalo en Configuración, Motor.'], 'não cabe na conversa.': ['does not fit in the chat.', 'no cabe en el chat.'], 'o PDF é só imagem, sem texto para ler.': ['the PDF is only an image, with no text to read.', 'el PDF es solo imagen, sin texto para leer.'],
  'o PDF não abriu (pode ter senha ou estar estragado).': ['the PDF did not open (it may have a password or be damaged).', 'el PDF no se abrió (puede tener contraseña o estar dañado).'],

  // recados que vêm do C#
  'Outro programa está usando a placa': ['Another program is using the card', 'Otro programa está usando la tarjeta'], 'Falta baixar o motor': ['The engine is not downloaded', 'Falta descargar el motor'], 'Falta baixar o modelo': ['The model is not downloaded', 'Falta descargar el modelo'],
  'Já há um download em andamento': ['A download is already running', 'Ya hay una descarga en curso'], 'Este motor não tem download': ['This engine has no download', 'Este motor no tiene descarga'], 'Ainda não há versão publicada': ['There is no published version yet', 'Todavía no hay versión publicada'], 'Não há versão nova instalada': ['There is no new version installed', 'No hay versión nueva instalada'],
  'O site não entregou o leitor de fotos': ['The site did not deliver the photo reader', 'El sitio no entregó el lector de fotos'], 'Falta espaço no disco': ['Not enough disk space', 'Falta espacio en el disco'], 'O arquivo baixado não confere com o publicado e foi apagado. Tente de novo': ['The downloaded file does not match the published one and was deleted. Try again', 'El archivo descargado no coincide con el publicado y se eliminó. Inténtalo de nuevo'],
  'Oficial da Fermion': ['Official, by Fermion', 'Oficial de Fermion'], 'Motor desconhecido': ['Unknown engine', 'Motor desconocido'], 'Pasta desconhecida': ['Unknown folder', 'Carpeta desconocida'], 'O Git não está instalado.': ['Git is not installed.', 'Git no está instalado.'], 'O Git demorou demais.': ['Git took too long.', 'Git tardó demasiado.'],
  'o arquivo não existe': ['the file does not exist', 'el archivo no existe'], 'o arquivo é grande demais para o editor': ['the file is too big for the editor', 'el archivo es demasiado grande para el editor'], 'O arquivo mudou no disco. Abra de novo antes de editar.': ['The file changed on disk. Open it again before editing.', 'El archivo cambió en el disco. Ábrelo de nuevo antes de editar.'],
  'não é um arquivo de texto em UTF-8': ['not a UTF-8 text file', 'no es un archivo de texto en UTF-8'], 'A pasta não foi escolhida ou não existe mais': ['The folder was not chosen or no longer exists', 'La carpeta no fue elegida o ya no existe'], 'Não há mudança nesse arquivo': ['There is no change in that file', 'No hay cambios en ese archivo'], 'Não há o que desfazer': ['There is nothing to undo', 'No hay nada que deshacer'],
  'IA desconhecida': ['Unknown AI', 'IA desconocida'], 'Nenhuma IA escolhida nas Configurações': ['No AI chosen in Settings', 'Ninguna IA elegida en la Configuración'], 'A chave tem espaço ou letra que não pode ter': ['The key has a space or a character it cannot have', 'La clave tiene un espacio o un carácter que no puede tener'],
  'falta a chave nas Configurações': ['the key is missing in Settings', 'falta la clave en la Configuración'], 'a chave foi recusada': ['the key was refused', 'la clave fue rechazada'], 'falta crédito na conta da chave': ['the account of this key has no credit', 'falta crédito en la cuenta de la clave'], 'limite de uso atingido': ['usage limit reached', 'límite de uso alcanzado'], 'recusou a pergunta': ['it refused the question', 'rechazó la pregunta'],
  'nada encontrado nos sites confiáveis': ['nothing found on the trusted sites', 'nada encontrado en los sitios de confianza'], 'a lista de sites confiáveis está vazia': ['the list of trusted sites is empty', 'la lista de sitios de confianza está vacía'],
  'o programa': ['the program', 'el programa'], 'cortado': ['cut', 'cortado'], 'parou antes do fim': ['stopped before the end', 'se detuvo antes del final'],
  'usa um banco num servidor': ['it uses a database on a server', 'usa una base de datos en un servidor'], 'ainda não há o que conferir nesta pasta': ['there is nothing to check in this folder yet', 'todavía no hay nada que comprobar en esta carpeta'], 'pedido de ferramenta inválido': ['invalid tool request', 'solicitud de herramienta no válida'],
  'só dá para abrir endereços achados na pesquisa': ['only addresses found by the search can be opened', 'solo se pueden abrir direcciones encontradas en la búsqueda'], 'o buscador recusou por excesso de pedidos; tente daqui a pouco': ['the search engine refused, too many requests; try again shortly', 'el buscador rechazó por exceso de solicitudes; inténtalo en un momento'], 'a página levou a um site fora da lista': ['the page led to a site outside the list', 'la página llevó a un sitio fuera de la lista'],
  'não é uma página de texto': ['not a text page', 'no es una página de texto'], 'o endereço não é da internet': ['the address is not on the internet', 'la dirección no es de internet'], 'o navegador não abriu': ['the browser did not open', 'el navegador no se abrió'],
  'a página parou de responder': ['the page stopped responding', 'la página dejó de responder'], 'o navegador fechou': ['the browser closed', 'el navegador se cerró'], 'O Windows não cifrou a chave': ['Windows did not encrypt the key', 'Windows no cifró la clave'],
  'o caminho sai da pasta do projeto': ['the path leaves the project folder', 'la ruta sale de la carpeta del proyecto'], 'esse caminho não pode ser usado': ['this path cannot be used', 'esa ruta no se puede usar'], 'o caminho passa por um atalho para fora': ['the path goes through a link to the outside', 'la ruta pasa por un enlace hacia afuera'],
  'Tamanho desconhecido': ['Unknown size', 'Tamaño desconocido'], 'Idioma desconhecido': ['Unknown language', 'Idioma desconocido'], 'Escolha desconhecida': ['Unknown choice', 'Opción desconocida'],
  'origem recusada': ['origin refused', 'origen rechazado'], 'nome inválido': ['invalid name', 'nombre no válido'], 'conversa inválida': ['invalid chat', 'chat no válido'],
  'Você': ['You', 'Tú'],
};

// Os textos com um número ou um nome no meio. O que fica entre parênteses também é traduzido, se estiver na lista
const MODELOS = [
  [/^(\d+) itens em (\d+) etapas$/, '$1 items in $2 steps', '$1 puntos en $2 etapas'],
  [/^ao começo da etapa (\d+)$/, 'to the start of step $1', 'al comienzo de la etapa $1'],
  [/^a página (\S+) não abriu: (.+)$/s, 'the page $1 did not open: $2', 'la página $1 no se abrió: $2'],
  [/^"(.+)" não é um site\.$/, '"$1" is not a site.', '"$1" no es un sitio.'],
  [/^Raciocínio (.+)$/, '$1 reasoning', 'Razonamiento $1'],
  [/^Pensou por (\d+) s$/, 'Thought for $1 s', 'Pensó $1 s'],
  [/^(Bom dia|Boa tarde|Boa noite), (.+)$/, '$1, $2', '$1, $2'],
  [/^Conversa: (\d+)% do que cabe$/, 'Chat: $1% of what fits', 'Chat: $1% de lo que cabe'],
  [/^([\d.,]+) de ([\d.,]+) tokens$/, '$1 of $2 tokens', '$1 de $2 tokens'],
  [/^Máxima em 3 min: (.+)$/, 'Highest in 3 min: $1', 'Máxima en 3 min: $1'],
  [/^Comentar a linha (\d+)$/, 'Comment on line $1', 'Comentar la línea $1'],
  [/^Apontar um defeito na tela (\d+)$/, 'Point out a defect on screen $1', 'Señalar un defecto en la pantalla $1'],
  [/^Resposta pronta: (.+)$/, 'Answer ready: $1', 'Respuesta lista: $1'],
  [/^Respondeu: (.+)$/s, 'Answered: $1', 'Respondió: $1'],
  [/^Regras desta pasta \((.+)\)$/, 'Rules of this folder ($1)', 'Reglas de esta carpeta ($1)'],
  [/^Enviar isto ao (.+)\?$/, 'Send this to $1?', '¿Enviar esto a $1?'],
  [/^Um programa em (.+) dá o mesmo erro depois de (\d+) tentativas de conserto\. Diga a causa provável e o conserto, com o código que muda, em até 300 palavras\.$/, 'A program in $1 gives the same error after $2 attempts to fix it. Give the likely cause and the fix, with the code that changes, in up to 300 words.', 'Un programa en $1 da el mismo error después de $2 intentos de corregirlo. Di la causa probable y la corrección, con el código que cambia, en hasta 300 palabras.'],
  [/^O mesmo erro continuou depois de (\d+) tentativas\.$/, 'The same error remained after $1 attempts.', 'El mismo error siguió después de $1 intentos.'],
  [/^Ainda com erro depois de (\d+) tentativas\.$/, 'Still failing after $1 attempts.', 'Sigue con error después de $1 intentos.'],
  [/^Parou na etapa (\d+): (.+) Escreva "continue" para tentar de novo\.$/s, 'Stopped at step $1: $2 Write "continue" to try again.', 'Se detuvo en la etapa $1: $2 Escribe "continue" para intentarlo de nuevo.'],
  [/^Pode ter senha ou chave: (.+)$/, 'May contain a password or key: $1', 'Puede tener contraseña o clave: $1'],
  [/^(\d+) fora do Git, não vão$/, '$1 not in Git, will not go', '$1 fuera de Git, no van'],
  [/^O Git não conseguiu: (.+)$/, 'Git could not do it: $1', 'Git no pudo: $1'],
  [/^Falta instalar: (.+)\. Instale ou desligue a conferência\.$/, '$1 is not installed. Install it or turn the check off.', 'Falta instalar: $1. Instálalo o desactiva la comprobación.'],
  [/^Falta instalar: (.+)$/, 'Not installed: $1', 'Falta instalar: $1'],
  [/^a API \((\d+) pedidos\)$/, 'the API ($1 requests)', 'la API ($1 solicitudes)'],
  [/^usa um banco num servidor \((.+)\)$/, 'it uses a database on a server ($1)', 'usa una base de datos en un servidor ($1)'],
  [/^O motor não abriu: (.+)$/s, 'The engine did not open: $1', 'El motor no se abrió: $1'],
  [/^O motor não respondeu \((.+)\)$/s, 'The engine did not answer ($1)', 'El motor no respondió ($1)'],
  [/^([\d.,]+ [MG]B) de ([\d.,]+ [MG]B)$/, '$1 of $2', '$1 de $2'],
  [/^([\d.,]+ [MG]B\/s) · menos de 2 min$/, '$1 · less than 2 min', '$1 · menos de 2 min'],
  [/^O download parou: (.+)$/s, 'The download stopped: $1', 'La descarga se detuvo: $1'],
  [/^A versão publicada não traz o arquivo (.+)$/, 'The published version does not include the file $1', 'La versión publicada no trae el archivo $1'],
  [/^O arquivo (.+) não está mais no Hugging Face$/, 'The file $1 is no longer on Hugging Face', 'El archivo $1 ya no está en Hugging Face'],
  [/^Cada linha é: peso tipo: lição\. Confira (.+)$/, 'Each line is: weight type: lesson. Check $1', 'Cada línea es: peso tipo: lección. Revisa $1'],
  [/^Escolha o arquivo do programa (.+)$/, 'Choose the file of the program $1', 'Elige el archivo del programa $1'],
  [/^O (Claude|GPT|Gemini) não respondeu nada$/, '$1 did not answer anything', '$1 no respondió nada'],
  [/^O (Claude|GPT|Gemini) não respondeu: (.+)$/s, '$1 did not answer: $2', '$1 no respondió: $2'],
  [/^O (Claude|GPT|Gemini) demorou mais de (\d+) minutos$/, '$1 took more than $2 minutes', '$1 tardó más de $2 minutos'],
  [/^o programa (\S+) não está instalado$/, 'the program $1 is not installed', 'el programa $1 no está instalado'],
  [/^erro (\d+)\.(.*)$/s, 'error $1.$2', 'error $1.$2'],
];

// As frases que formam a dica dos tokens e o relatório, trocadas uma a uma
const PEDACOS = [
  [/^(.+) lidos$/, '$1 read', '$1 leídos'], [/^(.+) escritos$/, '$1 written', '$1 escritos'], [/^(.+) reaproveitados$/, '$1 reused', '$1 reutilizados'], [/^placa até (.+)$/, 'card up to $1', 'tarjeta hasta $1'],
  [/^(\d+) de (\d+) itens$/, '$1 of $2 items', '$1 de $2 puntos'], [/^1 arquivo$/, '1 file', '1 archivo'], [/^(\d+) arquivos$/, '$1 files', '$1 archivos'],
];

const NOMES_DOS_IDIOMAS = { en: 'inglês', es: 'espanhol' };
let idioma = document.documentElement.lang;
const regiao = () => ({ en: 'en-US', es: 'es-ES' })[idioma] || 'pt-BR';

/** O texto no idioma da tela; sem tradução, ele mesmo. */
function t(texto) {
  const qual = ['en', 'es'].indexOf(idioma);
  if (qual < 0 || !texto) return texto;
  const [, antes, miolo, depois] = texto.match(/^(\s*)([^]*?)(\s*)$/);
  return antes + traduzir(miolo, qual) + depois;
}
function traduzir(texto, qual) {
  if (Object.hasOwn(TEXTOS, texto)) return TEXTOS[texto][qual];
  const pelo = modelos => {
    for (const [forma, ...saidas] of modelos) {
      const achado = texto.match(forma);
      if (achado) return saidas[qual].replace(/\$(\d)/g, (_, n) => t(achado[n]));
    }
  };
  const pronto = pelo(MODELOS) ?? pelo(PEDACOS);
  if (pronto !== undefined) return pronto;
  // "arquivo.txt: recado", "3 de 5 itens · 2 arquivos" e "10 lidos, 5 escritos; placa até 70 °C"
  for (const marca of [' · ', '; ', ', ']) {
    const partes = texto.split(marca);
    if (partes.length > 1 && texto.length < 300) { const novas = partes.map(t); if (novas.some((p, i) => p !== partes[i])) return novas.join(marca); }
  }
  const corte = texto.indexOf(': ');
  return corte < 0 ? texto : t(texto.slice(0, corte)) + ': ' + t(texto.slice(corte + 2));
}

// ---------- na tela ----------

const NAO_TRADUZIR = '[translate=no], .md, .balao, .corpo, pre, code, iframe, script, style, .arquivo > span';
const ATRIBUTOS = ['title', 'aria-label', 'placeholder'];
const originais = new WeakMap();     // de cada texto ou elemento, o português e o que foi posto no lugar

function trocarTexto(no) {
  if (!no.parentElement || no.parentElement.closest(NAO_TRADUZIR) && !no.parentElement.closest('.barra')) return;
  const antes = originais.get(no), original = antes && antes.posto === no.data ? antes.original : no.data, posto = t(original);
  originais.set(no, { original, posto });
  if (no.data !== posto) no.data = posto;
}
function trocarAtributos(el) {
  if (el.closest(NAO_TRADUZIR) && !el.closest('.barra')) return;
  const guardados = originais.get(el) || {};
  for (const nome of ATRIBUTOS) {
    const valor = el.getAttribute(nome);
    if (!valor) continue;
    const antes = guardados[nome], original = antes && antes.posto === valor ? antes.original : valor, posto = t(original);
    guardados[nome] = { original, posto };
    if (valor !== posto) el.setAttribute(nome, posto);
  }
  originais.set(el, guardados);
}
function trocarTudo(raiz) {
  if (raiz.nodeType === Node.TEXT_NODE) return trocarTexto(raiz);
  if (raiz.nodeType !== Node.ELEMENT_NODE) return;
  trocarAtributos(raiz);
  const andar = document.createTreeWalker(raiz, NodeFilter.SHOW_ELEMENT | NodeFilter.SHOW_TEXT);
  while (andar.nextNode()) andar.currentNode.nodeType === Node.TEXT_NODE ? trocarTexto(andar.currentNode) : trocarAtributos(andar.currentNode);
}
function mudarIdioma(novo) {
  idioma = document.documentElement.lang = novo;
  trocarTudo(document.body);
}

new MutationObserver(mudancas => {
  for (const m of mudancas) {
    if (m.type === 'childList') m.addedNodes.forEach(trocarTudo);
    else if (m.type === 'characterData') trocarTexto(m.target);
    else trocarAtributos(m.target);
  }
}).observe(document.body, { subtree: true, childList: true, characterData: true, attributes: true, attributeFilter: ATRIBUTOS });
trocarTudo(document.body);
