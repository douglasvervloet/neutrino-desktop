# DevJR

**English** · [Português](README.pt-BR.md) · [Español](README.es.md)

> Your local junior developer: it plans, writes and tests code on your own graphics card, and calls you when it gets stuck.

**Powered by Neutrino, Fermion Research.** This project is not official or endorsed by Fermion. Up to version 1.9.0 it was called Neutrino Desktop, and Junior N up to 1.12.0.

DevJR is a desktop app for [Neutrino-2](https://huggingface.co/FermionResearch/Neutrino-2), a local AI coding assistant for Windows and Linux. It runs on NVIDIA RTX 30 cards with 6 GB of VRAM or more (tested on an RTX 3060 Laptop). The app starts the model when you send the first message and shuts it down when you close the window. The screen and the answers are available in English, Portuguese and Spanish.

- **Engines**: in Settings, Engine tab (or the status at the bottom of the sidebar), with a description of each one, the downloads and the diagnostics. The list lives in `neutrino.json`; `Descricao` sets the text of an engine of yours. The bell only shows new versions.
- **Code in a folder**: choose the folder and ask. The model reads and writes its files; when it finishes, the app runs the folder command (such as `dotnet test`) and returns the error for it to fix, up to 10 times or until the same error comes back three times in a row. The check is optional: one click on the command turns it on or off. **See changes** shows what was removed and added in each file, to keep or undo one by one; **Undo** reverts them all. In a big project it searches by word and reads only the part it needs. The command runs on your computer with your permissions, on code written by the model: use a folder of your own and review the result, including the tests it writes.
- **Steps**: a big request in a folder (or one that mentions a file with the assignment) becomes a list of items and up to 8 steps. It does one at a time, checks it and notes what is done. At the end, a reviewer in a separate chat checks item by item: it only approves by showing the line of code, and whatever is missing goes back to be done. If it stops halfway, write `continue`.
- **Guide it**: write while it works; your note goes into the next step. With the clock (or Ctrl+Enter), the request is queued and starts when the current one ends; after an error, the queue waits for you.
- **Folder options** (the three dots): change the command, see and fix the plan before it starts, save each finished step to Git (only the files the model changed), **send to GitHub** and write the folder rules, in a `DEVJR.md` read on every request (an existing `AGENTS.md` works too).
- **Fix by pointing**: in See changes, click a line and say what to change. In a screenshot, click the defect: the model gets the name of the control and, with the photo reader, the marked picture.
- **Editor**: opens the folder files next to the chat, with colors. Select a part to ask for a change only there. The model is told what you saved, and nothing is written over a file that changed on disk.
- **Console programs**: with the Open option, it runs a copy with the arguments, files and answers of each case and compares the output with what the request asks for. It recognizes C#, VB .NET, F#, Python, JavaScript, TypeScript (with `node` in `package.json`), Java without Maven or Gradle, Go, Rust, C and C++ without CMake or a Makefile, Ruby, PHP, Dart, Kotlin, Perl, Lua and R, when what runs them is installed. Databases and files over 20 MB are not copied.
- **APIs**: a server without pages in ASP.NET (C# or VB .NET), Python or Node is started from a copy with no data. It sends the requests in sequence and checks the status and the response. The copy is told not to reach the internet, but a program can ignore that.
- **Solution with several projects**: if the program is not in the chosen folder, it looks up to two folders down. Among several, a windowed one comes first, then the API, the page and the console one.
- **Delete**: the model only deletes files it created in the request itself. Yours, never.
- **Database on a server**: if the project mentions SQL Server, Oracle, PostgreSQL, MySQL or MongoDB, the program is neither opened nor tested, because the test would write to real data. It is only compiled.
- **Scripts**: in a folder of PowerShell, bash or .bat, the check reads the files without running them and points out syntax errors, parameters the cmdlet does not have, missing labels and wrong line endings. With the Open option, it also really runs the script, isolated: only in a test folder, with no network, registry or services, and without seeing your files. On Windows, PowerShell and .bat use the system's own AppContainer; bash, and everything on Linux, uses `bubblewrap` (on Windows, inside WSL). Whatever needs the real computer is shown as not proven.
- **Guides and help**: short guides for SQL Server, Oracle, PostgreSQL, PowerShell, bash, .bat, classic ASP, VB .NET, F#, C and C++, Unity and React come with the app, and help on commands comes from your own computer. None of this uses the internet.
- **Protected programs**: the program under test runs in a copy of the folder and can only write there. Windows (or `bubblewrap`, on Linux) refuses to delete, change or create files elsewhere, write to the registry or create tasks. It can still read the computer and use the network, which it needs to work. For programs with Windows windows, for VB .NET ones and when Python or Node is installed just for your account, or if DevJR is inside your user folder, the protection is weaker: the program can still close other programs of yours. On Windows, FAT32 or exFAT drives are not protected: those formats do not keep permissions. The check command (`dotnet build`, `npm test`...) runs in the project folder itself, without this protection.
- **Languages**: it recognizes the ones in the table below, suggests the usual command and tells you if its program is not installed. Class tests are for C# only, and library lookup for .NET; using the screens is for Windows Forms and the web.
- **Unity**: it recognizes the project, leaves out what Unity generates and checks the scripts without opening Unity: C# 9 syntax, method names Unity would never call, `new` on a MonoBehaviour, files with another name, missing packages. Whether a name exists in the Unity library can only be seen there.
- **Web pages**: with the Open option, it opens the page in a hidden browser (Edge or Chrome, with an empty profile), looks for errors, covered buttons and cut-off text at desktop and phone sizes, and uses the page like a person. It works for file-only pages and for servers in ASP.NET, Python and Node; also for React built with Vite or Create React App, with the libraries already installed: the data server is not started, and the test steps say what it would answer. Next and Angular are not supported yet.
- **Use the screens**: in Windows Forms, with the Open option, it fills in, clicks and checks the result in a copy of the program with no data.
- **Open and test** (off at first; class tests are .NET only): turn on **Open** next to the folder command. When the code compiles, the app runs a short test written by the model, in a separate folder. If the program has windows, it first opens a copy, enters the screens through the buttons of the first one (except delete, send and the like) and points out errors and controls that are cut off or outside the window (Windows Forms). If the request touched a screen and the photo reader is installed, the model also sees the screens. This is code written by the model, within the limits of **Protected programs**.
- **Lessons**: when an error is fixed and everything passes, the model writes a short rule so it does not repeat it. The weight goes up when the error comes back or the lesson helps, and down when it does not; the heaviest go at the start of each request. In Settings you can edit, delete and change the weight (0 turns it off). They stay on your computer.
- **Photos**: attach, drag or paste a photo and ask about it. It needs the photo reader (636 MB, part of [Inkling-2-Mini](https://huggingface.co/thinkingmachines/Inkling-2-Mini), Apache-2.0): in Settings, Engine tab, click **Download** on the **Photo reader** line. It takes no extra card memory. It gets details wrong: check what matters.
- **Web**: the globe button lets the model search in that chat (through DuckDuckGo) and read the pages it finds. It is off at first: when on, what it searches leaves your computer. With a folder open, it cannot be turned on.
- **Trusted sites**: when coding in a folder, if the same error shows up twice, the app asks whether it may look it up. You see the text first (the error code and the names in it, without the ones it recognizes as from your project), can change it or refuse, and only the sites on the list are read. .NET errors go to Microsoft's official search, the others to DuckDuckGo. The list is changed in Settings; if empty, it never asks.
- **Long chat**: past 70% of what fits, the start becomes a summary and the chat goes on.
- **PDF, Office and text**: attach or drag a PDF, a Word, Excel or PowerPoint document (.docx, .xlsx, .pptx) or a text file. It sends the text that fits: formulas too, from spreadsheets; notes too, from slides. It reads the ones in the project folder by itself. Scanned (image only), password-protected or old-format files (.doc, .xls, .ppt) do not work.
- **Tokens**: below each answer, the total of the request, with every trip to the model; hover to see how many were read, written and reused.
- **Chat circle**: fills up as the chat takes the model's memory. Click it to see the numbers and compact: the start becomes a summary, and the last question and answer stay whole. Past 70%, this happens by itself.
- **Settings** (Ctrl+,): a switch for each feature. See the [full list](#settings).
- **GitHub**: the folder button downloads a project (`owner/project`) and the folder options send the work. Before that, you see each commit and file that will go out; it is sent to a separate branch, never to the main one, and opens a filled-in pull request for you to confirm on the site. It uses the computer's Git account; the app stores no password.
- **Help from another AI**: if DevJR gets stuck on the same error, it can ask Claude, GPT or Gemini. Off at first. Only the error and the latest changes go, in a text you see and can change or refuse.
- **Hot card**: at 87 °C or more for 30 seconds, the engine stops where it is and continues by itself at 78 °C, without losing the answer. **Continue** goes on without waiting.
- **Diagnostics**: in the Engine tab of Settings, copies the card, the memory and the speed of the latest answers, without chats or paths.
- **Instructions**: a text that applies to every chat.
- **Export**: in the chat menu, saves as Markdown.
- **Card monitor**: use, memory and temperature at the bottom left, with a graph of the last 3 minutes.
- **Start and Stop**: load the model on the card and free its memory.
- **Notification**: tells you when the answer is ready and the window is not in front.
- **Download**: in the same tab, downloads the engine (GitHub) and the model (Hugging Face) when they are missing or a new version comes out. Only when you click; the file is verified before use, and an interrupted download continues where it stopped.
- **Updates**: on start, the app tells you if there is a new version of itself or the engine and asks whether to update. The bell shows what is new, including versions of the model and the engines.
- **Privacy**: chats stay in the `conversas` folder. The internet is only used in the chat where you turn it on, when looking up an error or asking for help that you authorize, when downloading or sending a GitHub project, to check versions and to download the engine and the model (GitHub, PyPI and Hugging Face).

## Settings

Open them with the button next to the pencil or with Ctrl+comma. Each option applies right away and has a tip when you hover over it. Everything starts on, except quiet mode and help from another AI.

| Tab | Option | What it does |
|---|---|---|
| General | Language | Portuguese, English or Spanish, on the screen and in the answers. System follows the computer |
| General | Theme | The light or dark colors of the window. System follows the computer |
| General | Screen size | Makes letters, buttons and spacing bigger or smaller, from 80% to 200%. Also with Ctrl + and Ctrl −; Ctrl 0 goes back to 100% |
| General | Card memory | **Speed**: writes faster, with the helper model. **Context**: the longest chat that fits. **Automatic**: starts with speed and switches when the chat grows. Only with our engine |
| General | Quiet mode | The card uses less power and heats up less. On the RTX 3060 Laptop, 87 W instead of 129, writing 12% slower. It applies to every program on the computer (games and videos too), until you turn it off or close DevJR. The system asks for administrator permission when you turn it on. Starts off |
| General | Compact the chat automatically | At 70% of what fits, the start of the chat becomes a summary, and it goes on without restarting |
| General | Notify when finished | Shows a notification when the answer is ready and the window is not in front |
| General | Tell me about new versions on start | If there is a new version of the app or the engine, asks whether to update |
| General | Pause when the card is hot | At 87 °C for 30 seconds the engine stops; at 78 °C it continues where it was |
| Engine | List of engines | Chooses which engine runs the model, with a description of each one |
| Engine | Downloads | Engine, model, helper model and photo reader, with the size of each one: download, update or cancel |
| Engine | Model folder | Where the model files are. If you already have them, choose their folder |
| Engine | Diagnostics | Copies the card, the versions and what went wrong, without your chats |
| Web | Search the web | Shows the globe button. When it is on in a chat, the model searches and reads pages |
| Web | Look up repeated errors | If the same error shows up twice, shows the text and asks to look it up on the trusted sites |
| Web | Trusted sites | The only sites read when looking up an error |
| Coding | Split into steps | A big request becomes a list of items and up to 8 steps, done and checked one at a time |
| Coding | Fix errors automatically | Runs the folder command and fixes the errors, up to 10 attempts. When off, only shows the error |
| Coding | Test the program | With the folder option Open, tries the code in a short test or runs the console program |
| Coding | Use the screens | With the folder option Open, fills in, clicks and checks the result in a copy with no data |
| Coding | Look at the screenshots | With the photo reader, the model looks for defects in the program screens |
| Coding | Review item by item | After the steps, checks every requested item in the code, and whatever is missing gets done |
| Coding | Learn from mistakes | Keeps a short rule for each fixed error and uses it in the next requests |
| Coding | Lessons | Edit, delete or change the weight of each learned rule |
| AIs | Ask for help from | Claude, GPT or Gemini, when the same error comes back 3 times. Shows the question and only sends it if you say yes. Starts as None |
| AIs | Connection | **Program** uses the account of what is already installed (Claude Code, Codex or Antigravity). **Key** uses the API with nothing to install and is billed by use |
| AIs | Key and Model | The key stays on this computer only, outside `neutrino.json`: on Windows, encrypted for your account; on Linux, in a file only you can read |
| AIs | Test | Sends a short sentence to see if the AI answers |

## Tested languages

What was really run in the app, in version 1.14.0:

| Language | Status |
|---|---|
| C#, VB .NET, F# | Builds and runs the test cases. In C#, it also tests the classes |
| Windows Forms (C#) | Uses the screens: fills in, clicks and checks |
| ASP.NET (C# and VB .NET), Flask, Node | Starts a copy of the server and checks the answers |
| Python, JavaScript, TypeScript, Java | Runs the test cases |
| C and C++ | Runs the test cases. Proven with Clang; not with Visual Studio |
| HTML, React (Vite and Create React App) | Opens the page, looks for errors and uses it like a person |
| PowerShell, .bat, bash | Checks without running and runs isolated |
| Unity | Checks the scripts without Unity; the game itself, only there |
| Perl | Checks on Windows. Runs on Linux; the one that comes with Git does not run under the Windows protection |
| Go, Rust, PHP, Ruby, Dart, Swift, Kotlin, Lua, R | Recognizes them and, except for R, suggests the command; **not run yet** |
| SQL Server, Oracle, PostgreSQL, classic ASP | Guide only, no check |
| Word, Excel, PowerPoint (.docx, .xlsx, .pptx) | Reads the text, tables and formulas. Does not edit |

## Getting started

**[Download the latest version](../../releases/latest)**

1. You need an NVIDIA RTX 30 series card with 6 GB or more, an up-to-date driver and about 6 GB free on disk.
2. **Windows**: extract `DevJR-windows.zip` to a folder of yours (outside `Program Files`) and open `DevJR.exe`. The unknown program warning appears because it is not signed.
   **Linux**: put `DevJR-x86_64.AppImage` in a folder of its own, mark it as executable and open it. It needs WebKitGTK (Ubuntu: `sudo apt install libwebkit2gtk-4.1-0`).
3. The first time, the screen shows what is missing and one button: **Download everything** (5 GB). If the internet goes down, it waits and continues from where it stopped. If you already have the model, use **Change folder**.
4. When it finishes, the model starts by itself, in about 10 seconds. Write.

The helper model (138 MB, by Fermion) comes along: it guesses words ahead, and the model only checks them. Writing gets faster and the answers do not change. The photo reader (636 MB) is optional. Everything can also be downloaded later, in Settings, on the Engine tab.

On an RTX 3060 with 6 GB, with the card free:

| Card memory | Chat | New code |
|---|---|---|
| Speed | 64 thousand tokens | about 175 tokens per second |
| Context | 98 thousand tokens | about 100 tokens per second |
| Another program using part of the card | 32 thousand tokens | about 110 tokens per second |

Switching between them restarts the engine on the next question, and it reads the chat again: about 80 seconds for 60 thousand tokens. If another program takes the card while you work, writing gets slower until the next question, when the app restarts the engine.

## Use DevJR from other programs

With the engine on (**Start**), any program on this computer that accepts an OpenAI-compatible server can use the model:

| Field | Value |
|---|---|
| Address | `http://127.0.0.1:8098/v1` |
| Model | `neutrino-2` |
| Key | Any text; it is not checked |

To try it:

```bash
curl http://127.0.0.1:8098/v1/chat/completions -H "Content-Type: application/json" -d '{"messages":[{"role":"user","content":"17*3?"}]}'
```

- It only serves this computer. The port is set in `PortaDoMotor`, in `neutrino.json`.
- The other program talks straight to the model: steps, checks, folders and search belong to the app and are not included.
- Programs that only speak Anthropic's format, such as Claude Code, do not connect.

## Build

You need .NET 10.

```powershell
pwsh ferramentas\publicar.ps1 -Destino D:\DevJR
```

`neutrino.json`, next to the executable, holds the engines and the components (see `neutrino.exemplo.json`). Paths accept `{pasta}`, `{modelo}`, `{porta}`, `{contexto}` and `{kv}`.

For Linux:

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:DebugType=none -o saida/linux
bash ferramentas/montar-appimage.sh saida/linux saida/DevJR-x86_64.AppImage appimagetool-x86_64.AppImage
```

A new version is released by itself: just change `<Version>` in `DevJR.csproj` on `main`. The code is commented in Portuguese; the map of files is in the [Portuguese README](README.pt-BR.md#arquivos).

## Who made each part

The model is by [Fermion Research](https://huggingface.co/FermionResearch/Neutrino-2) and comes straight from there, under their license. The engine is [rtx30-engine-for-neutrino2](https://github.com/douglasvervloet/rtx30-engine-for-neutrino2), built on the ones by [Jan Bures](https://github.com/jan-bures/neutrino2-pascal) and [Michionlion](https://github.com/Michionlion/neutrino2-pascal). The window uses [Avalonia](https://github.com/AvaloniaUI/Avalonia), [SkiaSharp and HarfBuzzSharp](https://github.com/mono/SkiaSharp) (MIT), [ANGLE](https://github.com/google/angle) (BSD) and [.NET](https://github.com/dotnet/runtime) (MIT).
