# Local Voice Assistant

The assistant uses a Nuxt browser interface and a C# API hosted by DevTools.
It answers questions with a local Ollama model, transcribes microphone input
with Whisper, and can read answers aloud with Piper. Web search and source
retrieval are not implemented. Ordinary answers come from the selected model and
may be inaccurate or out of date; the optional story mode uses local notes.

See the [DevTools README](../README.md) for requirements, installation,
Piper and Whisper model setup, and how to start the assistant. Voice input and
speech output can be set up independently; text questions do not require them.

## Using the assistant

1. Start Ollama and install a local chat model, such as `qwen3.5:4b`.
2. In the right-hand **AI assistant** panel, click **Start**, wait until it
   changes to **Stop**, then choose **Open in browser**. The tray's **AI
   assistant** entry still starts the assistant if needed and opens the page.
   Select an installed model in the browser. Model names are sorted; hover the
   selected model or a dropdown option to see its full name.
3. Type a question, or select Polish or English under **Voice**, choose
   **Record question**, allow microphone access, and speak. Choose
   **Stop recording** when finished; recording also stops after 30 seconds.
   Alternatively, press and hold **Hold to talk** in the browser.
4. Review or edit the transcription, then choose **Send message**. To skip this
   review step, enable **Automatically send after recording or push-to-talk**
   in the composer. It is off by default and resets when the chat page is
   reopened. It applies to manual recording, on-screen hold-to-talk, and global
   push-to-talk. If you edit the draft during transcription, it is not auto-sent.
   Failed submissions keep the draft. Continuous listening has its own
   automatic submission behavior and is unaffected by this checkbox.

The message composer stays at the bottom while the conversation scrolls
independently. Voice recognition model, global shortcut activation, and
continuous listening controls are in the scrollable **Voice input settings**
sidebar card. On narrow screens the settings occupy a separately scrollable
area above the conversation.

Answers support Markdown. Enable **Read answer aloud** to generate speech
automatically, or use **Play answer** and **Stop playback**. Emoji and common
text emoticons are omitted from speech but remain visible in the conversation.
Use **Save answer audio** to download the latest answer as WAV in the selected
voice, generating it first if necessary without starting playback.
The **Text to speech** page generates and saves WAV audio from up to 8,000
characters without a chat or Ollama. Both features require the local Piper setup.
If browser
autoplay is blocked, use **Play answer**. The selected voice also sets the
recognition language; it does not translate the answer. Read-aloud is enabled
by default; turn it off if Piper is not installed.

Choose **Speech recognition model** in the browser. Multilingual Whisper Small
is recommended for better accuracy, at the cost of more processing time and
memory; Base is faster. Small is chosen initially when installed, otherwise Base
is used. The selection is saved per browser and applies to manual recording,
push-to-talk, and continuous listening. Stop continuous listening before
switching. If a selected model is missing, install it or choose another; the app
does not silently switch models. See the [setup instructions](../README.md#local-voice-recognition).
Recognition can still make mistakes, particularly with noise or unfamiliar
speech; review manual transcripts before sending.

The default model is `qwen3.5:4b`. Ollama must be running locally. The API
defaults to a 16,384-token context and disables thinking for responsiveness.

## Saved chats and prompt presets

The interface is a conversation: each request to Ollama's `/api/chat` includes
the successful user/assistant turns from the selected chat and the new question.
Use **New chat** for a separate topic, **Saved chats** to reopen one, and
**Delete chat** to remove it. A failed request leaves the draft for retry and
does not add a partial turn to history.

Chats, model selection, system prompts, and presets are saved in this browser's
local storage on this device, not in Ollama or a cloud account. They survive
page reloads but are not encrypted. Clearing browser site data removes them;
changing the frontend port or using `localhost` instead of `127.0.0.1` uses
separate storage. Save failures are displayed, and conflicting changes from
another tab require a reload instead of overwriting its chats.

The assistant panel's **Settings** provides a global system prompt and default preset.
Restart DevTools after changing them. New chats inherit these defaults;
existing chats keep their own settings. Use **Chat prompt and style** in the
**Chat settings** sidebar card to override them for a chat (settings stack above
the conversation on narrow screens). The preset's instruction is appended to the system
prompt and applies to future replies. Presets are Default, Pirate, Grumpy elder,
Warm/playful, Dramatic anime companion, and Nitwit. They change the model's
writing style, not the synthesized voice; adherence depends on the model.

Up to 100 chats are saved, subject to the browser's storage quota. Set **Context
window** per chat from 8,192 to 131,072 tokens. Larger windows require more RAM/VRAM
and support from the selected model; requesting a larger window does not increase
the model's trained context capacity.

Each request sends a rolling window of up to 30 complete recent turns plus the
new question. A conservative UTF-8 byte budget reserves space for instructions,
message framing, and up to 2,048 output tokens. This is not a model-specific
token count. Older pairs are omitted as needed, and a visible notice reports how
many turns the next request will omit. Full history stays visible and saved,
including after reload; omitted turns are not summarized and the model cannot
remember them. Shorten instructions or increase the context if the new question
alone does not fit. Automatic summarization is not implemented.

## Story mode: Lost

Start a new chat and select **Lost: Jack and Locke** under **Chat settings →
Story mode**, then choose a named episode under **Scenario**. You play Locke
and the model plays Jack at the **start** of that episode. Only knowledge
learned in earlier episodes is available. The default is S02E03, "Orientation".
Mode and episode are saved per chat and locked after the first successful
turn; start a new chat to change them without importing future knowledge.
Older story chats without a saved episode remain readable but cannot submit
new questions; start a new chat rather than reusing their unfiltered history.

Put the story pack at `story-packs\lost` alongside the application or in an
ancestor directory. In a development checkout this can be the repository's
`story-packs\lost` folder, so notes do not need to be stored on the system
drive. The pack must include `02-characters\jack-hatch-scene.md` and
`03-locations\the-swan.md`, plus the selected episode-named Markdown file in
`scenarios`, for example `scenarios\S02E03 - Orientation.md`. Scenario files
describe only the starting situation; do not put future plot outlines there.
Existing browser-saved chats still use the browser's usual storage.

Character and location files use `perspective: jack` in their YAML front matter,
`## General info` for spoiler-safe baseline facts, and `## S02E01 - Topic`
(or simply `## S02E01`) for facts Jack learns during an episode. Entries unlock
only when their episode is **earlier than** the selected scenario. Optional
`known_after: S02E01` hides an entire file, including its general info, until
after that episode. General info must never conceal future revelations.
Entries are observations or reports available to Jack, not everything shown
to the audience. Desmond's parallel scenes in S02E02 do not automatically
become Jack's memories.

Supported scenarios are S02E01-S02E04. At the start of S02E01 Jack has not
entered the hatch; at S02E02/S02E03 he recognizes Desmond but does not yet know
the protocol; at S02E04 he knows the film, alarm, numbers and reset.
The loader always includes the general info and latest eligible episode entry
from the Jack and hatch files. Other eligible entries are keyword-ranked, with
extra weight for titles/headings, and selected within the remaining budget.
Old stage-only notes and files without Jack's perspective are excluded.
Source/editor sections and unsupported prerequisite/spoiler-block metadata
are not retrieved. Malformed or missing required scene files produce an error.

This prototype does not implement embeddings, automatic per-character
viewpoint inference, unlockable clues, or a running simulation of episode
events. User statements can add new events during play. A local model can
still invent facts or recall spoilers from training despite filtered notes.

Story mode reserves 4,096 context-budget units for its instructions and notes,
so older turns can be omitted earlier. The model's existing chat prompt and
style preset still apply and may conflict with the scene. The pack's notes are
partially verified summaries; check their source index and licensing before
redistribution. Diagnostic logging, when enabled, includes retrieved notes in
the recorded Ollama request.

On desktop, settings fill the available viewport height and scroll independently
from the conversation, so a long chat does not stretch the sidebar.

## Diagnostic logs

The assistant panel's **Logs** button shows recent Node and backend output from
the current DevTools session, and the tail of
`%LOCALAPPDATA%\Ollama\server.log` if Ollama writes there. Ollama runs
independently, so its log may be unavailable or stored elsewhere. These service
logs can contain sensitive information; they are separate from the opt-in
conversation diagnostics below.

In the assistant panel's **Settings**, opt in to **Save assistant diagnostic logs** and
restart DevTools. Logging is disabled by default. Open the **Diagnostics** tab
in the top navigation; it loads the latest 100 entries from the current server
session. Click **Refresh logs** to update them:

- Whisper recording metadata (selected model, language, and byte count) and the exact
  recognized transcript, including speech discarded for not matching the wake
  phrase.
- The exact Ollama request: selected model, system prompt, full message history,
  and generation options, plus its answer or error.

Raw microphone audio is never saved. Text logs may contain private conversation
content. JSON-lines files are stored at
`%APPDATA%\Spawacz DevTools\assistant-logs\assistant.jsonl`, rotated at about
5 MiB into one `.previous` file. These files survive restarts; the browser
viewer shows only the current session. File-write errors appear in the viewer.
**Clear logs** deletes both files while logging is enabled. Disabling logging
stops new entries but does not delete existing files. Deleting a saved chat
does not delete its diagnostic entries.

## CPU and NVIDIA GPU recognition

Speech recognition previously shipped only the CPU NoAVX runtime. CPU is still
the default. For optional NVIDIA acceleration, enable **Prefer NVIDIA CUDA for
speech recognition** in the assistant panel's **Settings**, then fully exit and reopen
DevTools. The assistant's **Restart** button does not reload this process-wide
native runtime setting.

The application includes Whisper.net's CUDA 12 runtime and retains CPU support.
CUDA requires a compatible NVIDIA GPU/driver, the Visual C++ x64 redistributable,
and CUDA Toolkit 12.4.1 or newer in the CUDA 12 series, including discoverable
`cudart64_12.dll`, `cublas64_12.dll`, and `cublasLt64_12.dll`. Follow
[Whisper.net's CUDA 12 prerequisites](https://github.com/sandrohanea/whisper.net/tree/1.9.1#whispernetruntimecuda12)
and install the toolkit from NVIDIA. Its DLL directory must be on the process
PATH when DevTools starts. The toolkit is not installed automatically.

After recording speech, open **Diagnostics** and refresh. **Speech recognition
runtime** shows the requested and loaded backends. `Cuda12` means the CUDA
backend was loaded; `CpuNoAvx` means CPU. If CUDA was requested but cannot load,
a visible warning reports CPU fallback and setup steps. Before the first
transcription, the runtime is not initialized. Native runtime capability
information is shown too; it is not a GPU utilization measurement.

Some audio conversion, model loading, and inference work still uses CPU with
CUDA enabled. In Windows Task Manager inspect a CUDA/Compute GPU engine rather
than only the default 3D graph. Ollama selects its own CPU/GPU allocation
independently; run `ollama ps` while it generates an answer to see the
**PROCESSOR** column. Piper TTS remains CPU-based. None of these settings
offload all processing to GPU or start/stop Ollama.

## Voice adjustments

The installed native Piper CLI supports `--length_scale`: values below `1`
make speech faster (for example, `0.8`), and values above `1` make it slower.
It also supports `--noise_scale` and `--noise_w`, which adjust synthesis
variation, not reliably anger or happiness. These controls are not yet exposed
in the app.

The current Gosia and Alba voices are single-speaker models without an emotion
selector. Wording and punctuation can influence delivery slightly, but prompt
presets cannot reliably make Piper sound angry or happy. Reliable emotional
speech would require a suitable expressive voice/model or another TTS engine.

## Global push-to-talk and continuous listening

These features are disabled by default. In the assistant panel's **Settings**, enable the
desired options and restart DevTools. Open the assistant, select an installed
model and the appropriate voice language, and allow microphone access.

- For global push-to-talk, choose `Ctrl+Shift+Space`, `Ctrl+Alt+Space`,
  `Ctrl+Shift+F9`, `Mouse 4`, or `Mouse 5`. Mouse 4/5 are the side buttons.
  In one browser tab, click **Enable** for that shortcut.
  Hold it anywhere in Windows to record, then release it to transcribe. Review
  the resulting draft before submitting, or enable the composer's auto-send
  checkbox. The tab must remain open and connected;
  disable the shortcut in that tab before arming another. A shortcut conflict
  is reported by DevTools.
  Mouse buttons are monitored, not exclusively captured: other applications may
  still react to them. The armed assistant tab prevents their browser navigation
  action where supported. Background input polling may miss extremely short taps;
  hold the button while speaking.
- For continuous listening, click **Start continuous listening** in the browser.
  The microphone stays active until stopped or the page closes. Detected
  questions are transcribed and submitted automatically, without a review step.
  If **Require a wake phrase** is enabled, start the utterance with the
  configured phrase (the default is `asystencie`), followed by the question.
  If the phrase is spoken alone, begin the question within 15 seconds. Without
  a wake phrase, any detected utterance may be submitted automatically.
  Capture pauses while a draft exists or the assistant is busy, but the
  microphone remains active. Click **Stop continuous listening** to release it
  and cancel the current continuous transcription, chat request, or speech generation.
  Native recognition cleanup is awaited before another request can use the backend;
  stopping does not require restarting DevTools.

Speech detection and recognition are approximate: noise, misrecognition, or a
wrong language can cause missed or unintended submissions. Background tabs
may be throttled or suspended by the browser. The wake phrase must match the
beginning of the recognized text; it is not a dedicated wake-word detector.

## Services and status

DevTools starts the frontend on `127.0.0.1:21377` and the API on
`127.0.0.1:21378`; both stay running in the tray and stop when DevTools exits.
The frontend port can be changed in the DevTools settings window; restart
DevTools after changing it.
The frontend runs in a Windows job bound to DevTools, including its child
processes, so an application crash also terminates its Node processes.
DevTools does not start or stop Ollama, which is checked at `127.0.0.1:11434`.
The main window's assistant section shows frontend, backend, and Ollama status;
checks refresh every five seconds. The frontend and backend are normally
offline until the assistant is opened, while Ollama is checked independently.
The right-hand panel has **Start/Stop**, **Restart**, and **Open in browser**
buttons. Start becomes Stop only after both assistant services have started.
Stop cancels active backend requests, disconnects global push-to-talk, and stops
the owned frontend process tree without closing DevTools. Restart stops and
starts both services; it does not open another browser tab. Controls are
disabled while a lifecycle operation is in progress. Existing browser tabs can
be reloaded after a restart; re-arm their global shortcut as needed.

If a service is unavailable, check the status indicator and any error shown in
the app. Start Ollama separately if needed, and use **Retry** in the model
picker after installing a model. If the frontend or backend cannot start,
check that their ports are free and the frontend dependencies are installed;
DevTools will not reuse another process on either assistant port.
The frontend is loopback-only; HTTPS and access from other devices on the
local network are not yet implemented.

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

To check an installed Lost story pack and optionally make a real local request
with `qwen3.5:4b`, set `TEST_LOST_STORY_PACK` to the directory containing
`story-packs`, and set `TEST_LOST_STORY_OLLAMA=1` for the live request.

For the optional real frontend start/reopen/stop/restart check (requires free
ports 24012 and 21378), run from the repository root:

```powershell
$env:TEST_FRONTEND_LIFECYCLE = '1'
dotnet run --project Tests\AiAssistant\AssistantApiTests.csproj
Remove-Item Env:\TEST_FRONTEND_LIFECYCLE
```

For the optional real Piper-to-Whisper Polish speech test, see the
[DevTools README](../README.md#local-voice-recognition). It also cancels native
recognition mid-processing and verifies another transcription succeeds.
To exercise the preferred CUDA path as well, set `$env:TEST_WHISPER_CUDA = '1'`
before the local speech test. Also set `$env:TEST_REQUIRE_CUDA = '1'` to fail
instead of accepting CPU fallback, then remove both variables afterward.

See [ROADMAP.md](./ROADMAP.md) for planned milestones.
