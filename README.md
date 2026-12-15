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

Open **AI assistant** from the main window or tray menu. DevTools starts the
Nuxt development server on `127.0.0.1:21377` when needed and opens it in your
browser. It keeps the servers running while minimized to the tray and stops
both servers when DevTools exits. A dedicated section in the main window shows
the frontend, backend, and Ollama statuses, refreshed every five seconds.
Ollama is checked independently, even before the assistant is opened. DevTools
does not start or stop Ollama. If either assistant port is occupied, DevTools
reports an error instead of stopping or reusing another process.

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

Download the multilingual `ggml-base.bin` model (about 142 MiB) from the
[whisper.cpp models](https://huggingface.co/ggerganov/whisper.cpp/tree/main)
to `Modules\AiAssistant\Runtime\whisper\ggml-base.bin`. The CPU runtime is
provided by Whisper.net; Windows 11 and the Visual C++ 2022 x64 redistributable
are required. Review the Whisper model and runtime licenses before distribution.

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