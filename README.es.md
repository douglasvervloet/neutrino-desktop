# DevJR

[English](README.md) · [Português](README.pt-BR.md) · **Español**

> Tu desarrollador júnior local: planifica, programa y prueba en tu tarjeta gráfica, y te llama cuando se atasca.

**Powered by Neutrino, Fermion Research.** Este proyecto no es oficial de Fermion. Hasta la versión 1.9.0 se llamaba Neutrino Desktop, y Junior N hasta la 1.12.0.

DevJR es una aplicación de escritorio para [Neutrino-2](https://huggingface.co/FermionResearch/Neutrino-2), un asistente de programación con IA local para Windows y Linux. Funciona en tarjetas NVIDIA RTX 30 con 6 GB de VRAM o más (probado en una RTX 3060 Laptop). Enciende el modelo al enviar el primer mensaje y lo apaga al cerrar la ventana. La pantalla y las respuestas están en español, inglés y portugués.

- **Motores**: en Configuración, pestaña Motor (o en el estado, al pie de la barra lateral), con una descripción de cada uno, las descargas y el diagnóstico. La lista está en `neutrino.json`; `Descricao` cambia el texto de un motor tuyo. La campana solo muestra versiones nuevas.
- **Programar en una carpeta**: elige la carpeta y pide. El modelo lee y escribe sus archivos; al terminar, la aplicación ejecuta el comando de la carpeta (como `dotnet test`) y le devuelve el error para que lo corrija, hasta 10 veces o hasta que el mismo error vuelva tres veces seguidas. La comprobación es opcional: un clic en el comando la activa o desactiva. **Ver cambios** muestra lo que se quitó y lo que se añadió en cada archivo, para conservar o deshacer uno a uno; **Deshacer** los revierte todos. En un proyecto grande busca por palabra y lee solo el trozo. El comando se ejecuta en tu computadora con tus permisos, sobre código escrito por el modelo: usa una carpeta tuya y revisa el resultado, también los tests que escribe.
- **Etapas**: un pedido grande en una carpeta (o que cita un archivo con el enunciado) se vuelve una lista de puntos y hasta 8 etapas. Hace una por vez, la comprueba y anota lo que quedó listo. Al final, un revisor en un chat aparte comprueba punto por punto: solo aprueba mostrando la línea del código, y lo que falte vuelve para hacerse. Si se detiene a la mitad, escribe `continue`.
- **Orientar**: escribe mientras trabaja; el recado entra en el próximo paso. Con el reloj (o Ctrl+Enter), el pedido queda en la cola y empieza cuando acaba el actual; después de un error, la cola te espera.
- **Opciones de la carpeta** (los tres puntos): cambiar el comando, ver y corregir el plan antes de empezar, guardar en Git cada etapa lista (solo los archivos que cambió el modelo), **enviar a GitHub** y escribir las reglas de la carpeta, en un `DEVJR.md` que se lee en cada pedido (un `AGENTS.md` que ya exista también sirve).
- **Corregir señalando**: en Ver cambios, haz clic en una línea y di qué cambiar. En la foto de una pantalla, haz clic en el defecto: el modelo recibe el nombre del control y, con el lector de fotos, la foto marcada.
- **Editor**: abre los archivos de la carpeta al lado del chat, con colores. Selecciona un trozo para pedir un cambio solo ahí. El modelo se entera de lo que guardaste, y nada se escribe encima de un archivo que cambió en el disco.
- **Programas de consola**: con la opción Abrir, ejecuta una copia con los argumentos, los archivos y las respuestas de cada caso y compara la salida con la que exige el pedido. Reconoce C#, VB .NET, F#, Python, JavaScript, TypeScript (con `node` en `package.json`), Java sin Maven ni Gradle, Go, Rust, C y C++ sin CMake ni Makefile, Ruby, PHP, Dart, Kotlin, Perl, Lua y R, cuando está instalado lo que los ejecuta. Las bases de datos y los archivos de más de 20 MB no van a la copia.
- **APIs**: un servidor sin página en ASP.NET (C# o VB .NET), Python o Node se enciende en una copia sin datos. Hace las solicitudes en secuencia y comprueba el estado y la respuesta. La copia recibe la orden de no salir a internet, pero un programa puede ignorarla.
- **Solución con varios proyectos**: si el programa no está en la carpeta elegida, se busca hasta dos carpetas más abajo. Entre varios, vale el de ventanas, luego la API, la página y el de consola.
- **Eliminar**: el modelo solo elimina archivos que él mismo creó en el pedido. Los tuyos, nunca.
- **Base de datos en un servidor**: si el proyecto habla de SQL Server, Oracle, PostgreSQL, MySQL o MongoDB, el programa no se abre ni se prueba, porque la prueba escribiría en los datos reales. Solo se compila.
- **Scripts**: en una carpeta de PowerShell, bash o .bat, la comprobación lee los archivos sin ejecutarlos y señala errores de escritura, parámetros que el cmdlet no tiene, etiquetas que faltan y fin de línea equivocado. Con la opción Abrir, también ejecuta el script de verdad, aislado: solo en una carpeta de prueba, sin red, sin registro, sin servicios y sin ver tus archivos. En Windows, PowerShell y .bat usan el AppContainer del propio sistema; bash, y todo en Linux, usa `bubblewrap` (en Windows, dentro de WSL). Lo que necesita la computadora real aparece como no probado.
- **Guías y ayuda**: la aplicación trae guías cortas de SQL Server, Oracle, PostgreSQL, PowerShell, bash, .bat, ASP clásico, VB .NET, F#, C y C++, Unity y React, y la ayuda de los comandos viene de la propia computadora. Nada de esto usa internet.
- **Programas protegidos**: el programa en prueba se ejecuta en una copia de la carpeta y solo escribe allí. Windows (o `bubblewrap`, en Linux) rechaza borrar, cambiar o crear archivos en otros lugares, escribir en el registro y crear tareas. Todavía puede leer la computadora y usar la red, que necesita para funcionar. En los programas con ventanas de Windows, en los de VB .NET y cuando Python o Node está instalado solo para tu cuenta, o si DevJR está dentro de tu carpeta de usuario, la protección es menor: el programa todavía puede cerrar otros programas tuyos. En Windows, las unidades en FAT32 o exFAT quedan sin protección: esos formatos no guardan permisos. El comando de comprobación (`dotnet build`, `npm test`...) se ejecuta en la propia carpeta del proyecto, sin esa protección.
- **Lenguajes**: reconoce los de la tabla de abajo, sugiere el comando de costumbre y avisa si su programa no está instalado. La prueba de las clases es solo de C#, y la consulta a las bibliotecas, de .NET; usar las pantallas, de Windows Forms y de la web.
- **Unity**: reconoce el proyecto, deja fuera lo que Unity genera y comprueba los scripts sin abrir Unity: la sintaxis en C# 9, métodos que nunca llamaría, `new` en un MonoBehaviour, archivo con otro nombre, paquete que falta. Si un nombre de la biblioteca de Unity existe, solo se ve allí.
- **Páginas web**: con la opción Abrir, abre la página en un navegador oculto (Edge o Chrome, con perfil vacío), busca errores, botones tapados y texto cortado en tamaño de computadora y de celular, y usa la página como una persona. Sirve para páginas solo de archivos y para servidores en ASP.NET, Python y Node; también para React montado con Vite o Create React App, con las bibliotecas ya instaladas: el servidor de datos no se enciende, y los pasos de prueba indican qué respondería. Next y Angular todavía no.
- **Usar las pantallas**: en Windows Forms, con la opción Abrir, rellena, hace clic y comprueba el resultado en una copia del programa sin datos.
- **Abrir y probar** (apagado al inicio; la prueba de las clases es solo de .NET): activa **Abrir** al lado del comando de la carpeta. Cuando el código compila, la aplicación ejecuta una prueba corta escrita por el modelo, en una carpeta aparte. Si el programa tiene ventanas, abre antes una copia, entra en las pantallas por los botones de la primera (menos los de eliminar, enviar y parecidos) y señala errores y controles cortados o fuera del área (Windows Forms). Si el pedido tocó una pantalla y el lector de fotos está instalado, el modelo también ve las pantallas. Es código escrito por el modelo, con los límites de **Programas protegidos**.
- **Lecciones**: cuando un error se corrige y todo pasa, el modelo anota una regla corta para no repetirlo. El peso sube cuando el error vuelve o la lección ayuda, y baja cuando no ayuda; las más pesadas van al comienzo de cada pedido. En la Configuración se pueden corregir, borrar y cambiar de peso (0 las desactiva). Se quedan solo en tu computadora.
- **Fotos**: adjunta, arrastra o pega una foto y pregunta sobre ella. Necesita el lector de fotos (636 MB, parte de [Inkling-2-Mini](https://huggingface.co/thinkingmachines/Inkling-2-Mini), Apache-2.0): en Configuración, pestaña Motor, haz clic en **Descargar** en la línea **Lector de fotos**. No ocupa más memoria de la tarjeta. Se equivoca en detalles: comprueba lo importante.
- **Internet**: el botón del globo deja que el modelo busque en ese chat (por DuckDuckGo) y lea las páginas encontradas. Viene apagado: encendido, lo que busca sale de tu computadora. Con una carpeta abierta, no se enciende.
- **Sitios de confianza**: al programar en una carpeta, si el mismo error aparece dos veces, la aplicación pregunta si puede buscarlo. Ves el texto antes (el código del error y los nombres citados, sin los que reconoce como de tu proyecto), puedes cambiarlo o rechazarlo, y solo se leen los sitios de la lista. Los errores de .NET van a la búsqueda oficial de Microsoft, y los demás a DuckDuckGo. La lista se cambia en la Configuración; vacía, nunca pregunta.
- **Chat largo**: al pasar del 70% de lo que cabe, el comienzo se vuelve un resumen y el chat continúa.
- **PDF, Office y texto**: adjunta o arrastra un PDF, un documento de Word, Excel o PowerPoint (.docx, .xlsx, .pptx) o un archivo de texto. Se envía el texto que quepa: de las hojas de cálculo, también las fórmulas; de las diapositivas, también las notas. Los que están en la carpeta del proyecto los lee solo. Escaneado (solo imagen), con contraseña o en formato antiguo (.doc, .xls, .ppt) no sirve.
- **Tokens**: debajo de cada respuesta, el total del pedido, con todas las idas al modelo; al pasar el ratón, cuántos se leyeron, escribieron y reutilizaron.
- **Círculo del chat**: se llena a medida que el chat ocupa la memoria del modelo. Haz clic para ver los números y compactar: el comienzo se vuelve un resumen, y la última pregunta y la respuesta quedan enteras. Al pasar del 70%, ocurre solo.
- **Configuración** (Ctrl+,): un interruptor para cada función. Mira la [lista completa](#configuración).
- **GitHub**: el botón de la carpeta descarga un proyecto (`dueño/proyecto`) y las opciones de la carpeta envían el trabajo. Antes ves cada commit y archivo que va a salir; se envía a una rama aparte, nunca a la principal, y abre el pull request rellenado para que lo confirmes en el sitio. Usa la cuenta de Git de la computadora; la aplicación no guarda contraseñas.
- **Ayuda de otra IA**: si DevJR se atasca en el mismo error, puede preguntar a Claude, GPT o Gemini. Apagada al inicio. Van solo el error y los últimos cambios, en un texto que ves, puedes cambiar o rechazar.
- **Tarjeta caliente**: con 87 °C o más durante 30 segundos, el motor se detiene donde está y sigue solo a los 78 °C, sin perder la respuesta. **Continuar** sigue sin esperar.
- **Diagnóstico**: en la pestaña Motor de la Configuración, copia la tarjeta, la memoria y la velocidad de las últimas respuestas, sin chats ni rutas.
- **Instrucciones**: un texto que vale para todos los chats.
- **Exportar**: en el menú del chat, guarda en Markdown.
- **Monitor de la tarjeta**: uso, memoria y temperatura abajo a la izquierda, con el gráfico de los últimos 3 minutos.
- **Iniciar y Detener**: cargan el modelo en la tarjeta y liberan su memoria.
- **Notificación**: avisa cuando la respuesta está lista y la ventana no está al frente.
- **Descarga**: en la misma pestaña, descarga el motor (GitHub) y el modelo (Hugging Face) cuando faltan o cuando sale una versión nueva. Solo con tu clic; el archivo se comprueba antes de usarlo y una descarga interrumpida sigue donde se detuvo.
- **Actualizaciones**: al abrir, la aplicación avisa si salió una versión nueva de ella o del motor y pregunta si puede actualizar. La campana muestra lo nuevo, también las versiones del modelo y de los motores.
- **Privacidad**: los chats quedan en la carpeta `conversas`. Internet solo se usa en el chat en que lo enciendes, al buscar un error o pedir una ayuda que autorizas, al descargar o enviar un proyecto de GitHub, para ver las versiones y para descargar el motor y el modelo (GitHub, PyPI y Hugging Face).

## Configuración

Ábrela con el botón al lado del lápiz o con Ctrl+coma. Cada opción vale al instante y trae una ayuda al pasar el ratón. Todo viene encendido, menos el modo silencioso y la ayuda de otra IA.

| Pestaña | Opción | Qué hace |
|---|---|---|
| General | Idioma | Portugués, inglés o español, en la pantalla y en las respuestas. En Sistema, sigue el de la computadora |
| General | Tema | Los colores claros u oscuros de la ventana. En Sistema, sigue los de la computadora |
| General | Tamaño de la pantalla | Aumenta o reduce letras, botones y espacios, del 80% al 200%. También con Ctrl + y Ctrl −; Ctrl 0 vuelve al 100% |
| General | Memoria de la tarjeta | **Velocidad**: escribe más rápido, con el modelo auxiliar. **Contexto**: el chat más largo que quepa. **Automático**: empieza en velocidad y cambia cuando el chat crece. Solo en nuestro motor |
| General | Modo silencioso | La tarjeta gasta y se calienta menos. En la RTX 3060 Laptop, 87 W en vez de 129, escribiendo un 12% más lento. Vale para todos los programas de la computadora (juegos y videos también), hasta que lo apagues o cierres DevJR. El sistema pide permiso de administrador al encenderlo. Empieza apagado |
| General | Compactar el chat automáticamente | Al 70% de lo que cabe, el comienzo del chat se vuelve un resumen, y sigue sin reiniciarse |
| General | Avisar al terminar | Muestra una notificación cuando la respuesta está lista y la ventana no está al frente |
| General | Avisar de versión nueva al abrir | Si hay una versión nueva de la aplicación o del motor, pregunta si puede actualizar |
| General | Pausar con la tarjeta caliente | Con 87 °C durante 30 segundos, el motor se detiene; a los 78 °C, sigue donde estaba |
| Motor | Lista de motores | Elige qué motor abre el modelo, con una descripción de cada uno |
| Motor | Descargas | Motor, modelo, modelo auxiliar y lector de fotos, con el tamaño de cada uno: descargar, actualizar o cancelar |
| Motor | Carpeta del modelo | Dónde están los archivos del modelo. Si ya los tienes, elige su carpeta |
| Motor | Diagnóstico | Copia la tarjeta, las versiones y lo que falló, sin tus chats |
| Internet | Buscar en internet | Muestra el botón del globo. Activado en un chat, el modelo busca y lee páginas |
| Internet | Buscar errores repetidos | Si el mismo error aparece dos veces, muestra el texto y pregunta si puede buscarlo en los sitios de confianza |
| Internet | Sitios de confianza | Los únicos sitios que se leen al buscar un error |
| Programar | Dividir en etapas | Un pedido grande se vuelve una lista de puntos y hasta 8 etapas, hechas y comprobadas una por una |
| Programar | Corregir errores automáticamente | Ejecuta el comando de la carpeta y corrige los errores, hasta 10 intentos. Apagado, solo muestra el error |
| Programar | Probar el programa | Con la opción Abrir de la carpeta, prueba el código en un test corto o ejecuta el programa de consola |
| Programar | Usar las pantallas | Con la opción Abrir de la carpeta, rellena, hace clic y comprueba el resultado en una copia sin datos |
| Programar | Mirar las fotos de las pantallas | Con el lector de fotos, el modelo busca defectos en las pantallas del programa |
| Programar | Revisar punto por punto | Al final de las etapas, comprueba cada punto del pedido en el código, y lo que falte se hace |
| Programar | Aprender de los errores | Guarda una regla corta de cada error corregido y la usa en los próximos pedidos |
| Programar | Lecciones | Corregir, borrar o cambiar el peso de cada regla aprendida |
| IAs | Pedir ayuda a | Claude, GPT o Gemini, cuando el mismo error vuelve 3 veces. Muestra la pregunta y solo la envía si dices que sí. Viene en Ninguna |
| IAs | Conexión | **Programa** usa la cuenta de lo que ya está instalado (Claude Code, Codex o Antigravity). **Clave** usa la API sin instalar nada y se cobra por uso |
| IAs | Clave y Modelo | La clave queda solo en esta computadora, fuera de `neutrino.json`: en Windows, cifrada para tu cuenta; en Linux, en un archivo que solo tú puedes leer |
| IAs | Probar | Envía una frase corta para ver si la IA responde |

## Lenguajes probados

Lo que se ejecutó de verdad en la aplicación, en la versión 1.14.0:

| Lenguaje | Situación |
|---|---|
| C#, VB .NET, F# | Compila y ejecuta los casos de prueba. En C#, también prueba las clases |
| Windows Forms (C#) | Usa las pantallas: rellena, hace clic y comprueba |
| ASP.NET (C# y VB .NET), Flask, Node | Abre una copia del servidor y comprueba las respuestas |
| Python, JavaScript, TypeScript, Java | Ejecuta los casos de prueba |
| C y C++ | Ejecuta los casos de prueba. Probado con Clang; con Visual Studio, no |
| HTML, React (Vite y Create React App) | Abre la página, busca errores y la usa como una persona |
| PowerShell, .bat, bash | Comprueba sin ejecutar y ejecuta aislado |
| Unity | Comprueba los scripts sin Unity; el juego, solo allí |
| Perl | Comprueba en Windows. Se ejecuta en Linux; el que viene con Git no se ejecuta con la protección de Windows |
| Go, Rust, PHP, Ruby, Dart, Swift, Kotlin, Lua, R | Los reconoce y, menos en R, sugiere el comando; **aún no ejecutados** |
| SQL Server, Oracle, PostgreSQL, ASP clásico | Solo la guía, sin comprobación |
| Word, Excel, PowerPoint (.docx, .xlsx, .pptx) | Lee el texto, las tablas y las fórmulas. No edita |

## Empezar

**[Descargar la versión más nueva](../../releases/latest)**

1. Necesitas una tarjeta NVIDIA de la serie RTX 30 con 6 GB o más, el controlador actualizado y unos 6 GB libres en el disco.
2. **Windows**: extrae `DevJR-windows.zip` en una carpeta tuya (fuera de `Archivos de programa`) y abre `DevJR.exe`. El aviso de programa desconocido aparece porque no está firmado.
   **Linux**: pon `DevJR-x86_64.AppImage` en una carpeta solo para él, márcalo como ejecutable y ábrelo. Necesita WebKitGTK (Ubuntu: `sudo apt install libwebkit2gtk-4.1-0`).
3. La primera vez, la pantalla muestra lo que falta y un botón: **Descargar todo** (5 GB). Si se cae internet, espera y continúa desde donde quedó. Si ya tienes el modelo, usa **Cambiar la carpeta**.
4. Cuando termina, el modelo se enciende solo, en unos 10 segundos. Escribe.

El modelo auxiliar (138 MB, de Fermion) viene incluido: adelanta palabras, y el modelo solo las comprueba. La escritura es más rápida y las respuestas no cambian. El lector de fotos (636 MB) es opcional. Todo se puede descargar también después, en Configuración, en la pestaña Motor.

En una RTX 3060 de 6 GB, con la tarjeta libre:

| Memoria de la tarjeta | Chat | Código nuevo |
|---|---|---|
| Velocidad | 64 mil tokens | unos 175 tokens por segundo |
| Contexto | 98 mil tokens | unos 100 tokens por segundo |
| Otro programa usando parte de la tarjeta | 32 mil tokens | unos 110 tokens por segundo |

Cambiar de uno a otro reinicia el motor en la próxima pregunta, y este relee el chat: unos 80 segundos para 60 mil tokens. Si otro programa toma la tarjeta durante el uso, la escritura se vuelve más lenta hasta la pregunta siguiente, cuando la aplicación reinicia el motor.

## Usar DevJR desde otros programas

Con el motor encendido (**Iniciar**), cualquier programa de esta computadora que acepte un servidor en el formato de OpenAI puede usar el modelo:

| Campo | Valor |
|---|---|
| Dirección | `http://127.0.0.1:8098/v1` |
| Modelo | `neutrino-2` |
| Clave | Cualquier texto; no se comprueba |

Para probar:

```bash
curl http://127.0.0.1:8098/v1/chat/completions -H "Content-Type: application/json" -d '{"messages":[{"role":"user","content":"17*3?"}]}'
```

- Solo atiende a esta computadora. El puerto se cambia en `PortaDoMotor`, en `neutrino.json`.
- El otro programa habla directo con el modelo: etapas, comprobación, carpetas y búsqueda son de la aplicación y no van incluidas.
- Los programas que solo hablan el formato de Anthropic, como Claude Code, no se conectan.

## Compilar

Necesitas .NET 10.

```powershell
pwsh ferramentas\publicar.ps1 -Destino D:\DevJR
```

`neutrino.json`, al lado del ejecutable, guarda los motores y los componentes (mira `neutrino.exemplo.json`). En las rutas valen `{pasta}`, `{modelo}`, `{porta}`, `{contexto}` y `{kv}`.

Para Linux:

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:DebugType=none -o saida/linux
bash ferramentas/montar-appimage.sh saida/linux saida/DevJR-x86_64.AppImage appimagetool-x86_64.AppImage
```

Una versión nueva sale sola: basta cambiar `<Version>` en `DevJR.csproj` en `main`. El código está comentado en portugués; el mapa de archivos está en el [README en portugués](README.pt-BR.md#arquivos).

## De quién es cada parte

El modelo es de [Fermion Research](https://huggingface.co/FermionResearch/Neutrino-2) y viene directo de allí, con su licencia. El motor es [rtx30-engine-for-neutrino2](https://github.com/douglasvervloet/rtx30-engine-for-neutrino2), hecho sobre el de [Jan Bures](https://github.com/jan-bures/neutrino2-pascal) y el de [Michionlion](https://github.com/Michionlion/neutrino2-pascal). La ventana usa [Avalonia](https://github.com/AvaloniaUI/Avalonia), [SkiaSharp y HarfBuzzSharp](https://github.com/mono/SkiaSharp) (MIT), [ANGLE](https://github.com/google/angle) (BSD) y [.NET](https://github.com/dotnet/runtime) (MIT).
