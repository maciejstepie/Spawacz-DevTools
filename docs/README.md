# Local Voice Assistant

The assistant uses a Nuxt browser interface and a C# API hosted by DevTools.
It answers questions with a local Ollama model, transcribes microphone input
with Whisper, and can read answers aloud with Piper. Web search and source
retrieval are not implemented; answers come from the selected model and may be
inaccurate or out of date.

See the [DevTools README](../README.md) for requirements, installation,
Piper and Whisper model setup, and how to start the assistant. Voice input and
speech output can be set up independently; text questions do not require them.

## Using the assistant

1. Start Ollama and install a local chat model, such as `qwen3.5:4b`.
2. Open **AI assistant** in the DevTools window or tray menu and select an
   installed model in the browser.
3. Type a question, or select Polish or English under **Voice**, choose
   **Record question**, allow microphone access, and speak. Choose
   **Stop recording** when finished; recording also stops after 30 seconds.
4. Review or edit the transcription, then choose **Ask assistant**. Recording
   does not submit the question automatically.

Answers support Markdown. Enable **Read answer aloud** to generate speech
automatically, or use **Play answer** and **Stop playback**. If browser
autoplay is blocked, use **Play answer**. The selected voice also sets the
recognition language; it does not translate the answer. Read-aloud is enabled
by default; turn it off if Piper is not installed.

The default model is `qwen3.5:4b`. Ollama must be running locally. The API
requests an 8,192-token context and disables thinking for responsiveness.

## Services and status

DevTools starts the frontend on `127.0.0.1:21377` and the API on
`127.0.0.1:21378`; both stay running in the tray and stop when DevTools exits.
DevTools does not start or stop Ollama, which is checked at `127.0.0.1:11434`.
The main window's assistant section shows frontend, backend, and Ollama status;
checks refresh every five seconds. The frontend and backend are normally
offline until the assistant is opened, while Ollama is checked independently.

If a service is unavailable, check the status indicator and any error shown in
the app. Start Ollama separately if needed, and use **Retry** in the model
picker after installing a model. If the frontend or backend cannot start,
check that their ports are free and the frontend dependencies are installed;
DevTools will not reuse another process on either assistant port.

## Privacy and licensing

Microphone audio is sent to the loopback API for local transcription, not to
a cloud speech service. Chat requests go to the local Ollama service. Model and
dependency downloads require network access; the current assistant does not
perform web research.

Piper is GPL-3.0 licensed; voice models have their own licenses. Review the
[Polish voice card](https://huggingface.co/rhasspy/piper-voices/blob/main/pl/pl_PL/gosia/medium/MODEL_CARD)
and [English voice card](https://huggingface.co/rhasspy/piper-voices/blob/main/en/en_GB/alba/medium/MODEL_CARD)
before using or distributing them. Review the Whisper runtime and model
licenses before distribution as well.

## Checks

From the DevTools repository:

```powershell
dotnet run --project Tests\AiAssistant\AssistantApiTests.csproj
Set-Location Modules\AiAssistant\Frontend
pnpm run test
pnpm exec nuxt typecheck
```

For the optional real Piper-to-Whisper Polish speech test, see the
[DevTools README](../README.md#local-voice-recognition).

See [ROADMAP.md](./ROADMAP.md) for planned milestones.
