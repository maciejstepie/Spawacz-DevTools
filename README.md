# Spawacz DevTools

## AI assistant (development)

The AI assistant interface is a Nuxt module under `Modules\AiAssistant\Frontend`.
Install Node.js 22.18 or newer, pnpm, the .NET 11 ASP.NET Core runtime,
and the frontend dependencies:

```powershell
Set-Location 'Modules\AiAssistant\Frontend'
pnpm install
```

Start Ollama locally and install a chat model, for example
`ollama pull qwen3.5:4b`. The C# backend starts with the assistant on
`127.0.0.1:21378`; Python is not required.

Use **Start** in the main window's right-hand assistant panel, then **Open in
browser**, or open **AI assistant** from the tray menu. DevTools starts the
Nuxt development server on `127.0.0.1:21377` when needed and opens it in your
browser. It keeps the servers running while minimized to the tray and stops
both servers when DevTools exits. A dedicated section in the main window shows
the frontend, backend, and Ollama statuses, refreshed every five seconds.
Ollama is checked independently, even before the assistant is opened. DevTools
does not start or stop Ollama. If either assistant port is occupied, DevTools
reports an error instead of stopping or reusing another process.
The assistant panel also provides **Stop** and **Restart** without exiting
DevTools. The browser has a pinned message composer, an opt-in voice auto-send
checkbox, and a top-level **Diagnostics** tab.

Use **Settings** in the assistant panel to configure the frontend
port, global push-to-talk, and optional continuous listening with a wake
phrase, plus a default system prompt, style preset, and opt-in text logs.
General application settings remain in the main window and tray menu.
The assistant panel's **Logs** button shows recent Node and backend output from
the current DevTools session, plus the tail of Ollama's
`%LOCALAPPDATA%\Ollama\server.log` when available. DevTools does not control
Ollama's logging or location. These logs may contain sensitive information.
The browser supports locally saved chats and contextual follow-up questions.
Choose a per-chat context window with a visible rolling-history notice for long
conversations. Answers can be saved as WAV, and **Text to speech** generates
standalone audio. Global push-to-talk also supports Mouse 4 and Mouse 5.
Restart DevTools after changing assistant settings. The backend
remains on `127.0.0.1:21378`. LAN access is not yet implemented.

This is a development integration: Node.js, pnpm, the frontend source, and its
installed dependencies must remain available. It does not package or host a
production frontend. See the [assistant guide](./docs/README.md) for usage,
status indicators, and current limitations.

### Local speech setup

Reading answers aloud is optional and requires the native Windows Piper CLI from
[Piper 1.9.1](https://github.com/OHF-Voice/piper1-gpl/tree/v1.9.1/libpiper)
and voice models. Follow its Windows build instructions, then copy everything
from its `install\bin` directory to `Modules\AiAssistant\Runtime\piper`.
The directory must contain `piper_exe.exe`, its DLLs, and `espeak-ng-data`.
The older 2023 Piper binary is not compatible with the current voices.

Copy the `pl_PL-gosia-medium.onnx` and `en_GB-alba-medium.onnx` voice files
and their `.onnx.json` configuration files to
`Modules\AiAssistant\Runtime\voices`. They can be reused from the original
Python project or downloaded from the
[Piper voices collection](https://huggingface.co/rhasspy/piper-voices).
These local runtime files are ignored by Git. Piper is GPL-3.0 licensed and
voice models have their own licenses; review them before distribution.

### Local voice recognition

Voice input is optional. The **Record question** button records up to 30 seconds
from the microphone and transcribes it locally with Whisper. Select Polish or
English under Voice; the recognized text is placed in the question field for
review before submission.
Microphone access requires browser permission. Audio is not sent to a cloud service.
Continuous listening is disabled by default; when enabled and started in the
browser, detected questions are submitted automatically. See the
[assistant guide](./docs/README.md#global-push-to-talk-and-continuous-listening)
for activation, privacy, and recognition limitations.

Download at least one multilingual model from the
[whisper.cpp models](https://huggingface.co/ggerganov/whisper.cpp/tree/main):
`ggml-base.bin` (142 MiB, faster) or `ggml-small.bin` (466 MiB, usually
more accurate but slower). Place it in `Modules\AiAssistant\Runtime\whisper`.
Choose the installed model under **Speech recognition model** in the assistant;
Small is selected initially if installed. The choice is saved in browser storage.
The CPU runtime is provided by Whisper.net, with an optional NVIDIA CUDA 12
backend enabled in DevTools assistant settings. CUDA needs a compatible driver and
CUDA 12 toolkit DLLs on PATH; see [GPU setup](./docs/README.md#cpu-and-nvidia-gpu-recognition).
The Diagnostics tab reports the loaded runtime and warns about CPU fallback.
Windows 11 and the Visual C++ 2022
x64 redistributable are required. Review the Whisper model and runtime licenses
before distribution.

Run the C# API checks with:

```powershell
dotnet run --project Tests\AiAssistant\AssistantApiTests.csproj
```

With Piper and the Whisper model installed, also run the real local Polish
speech round-trip:

```powershell
$env:TEST_LOCAL_SPEECH = '1'
dotnet run --project Tests\AiAssistant\AssistantApiTests.csproj
Remove-Item Env:\TEST_LOCAL_SPEECH
```

To test the installed Small model as well, set `$env:TEST_WHISPER_SMALL = '1'`
before the command and remove it afterward.