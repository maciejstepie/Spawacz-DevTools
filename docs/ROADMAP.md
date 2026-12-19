# Local Voice Assistant Roadmap

## Goal

Build a push-to-talk assistant that recognizes speech locally, researches
questions on the web, and reads its answers aloud using local speech synthesis.

Example: "Tell me about turtles" triggers a web search, retrieves relevant
sources such as Wikipedia, and produces a short spoken answer with source links
available in the interface.

## Architecture

The assistant is implemented as a module of the C# Windows DevTools application.
The C# application hosts an ASP.NET Core API on `127.0.0.1:21378` and starts
the Nuxt, Nuxt UI, and Tailwind frontend on `127.0.0.1:21377`. Ollama and Piper
run locally, and Whisper.net performs local speech recognition in the backend.

Python is no longer used by the assistant.

1. Capture microphone audio while the user activates push-to-talk.
2. Transcribe the audio with a local speech recognition model.
3. Use a local Ollama language model to interpret the question and request tools.
4. Search the web and extract readable text from relevant pages.
5. Use Ollama to summarize the sources and prepare an answer.
6. Synthesize speech locally and play it.

Speech synthesis uses the native local Piper executable. Speech recognition uses
the multilingual Whisper base model. The current interface supports manual
recording, on-screen and global push-to-talk, and opt-in continuous listening
with an optional wake phrase. Manual transcriptions require submission;
continuous listening submits detected questions automatically. Web research
and secure LAN access are not implemented.

## Proposed Stack

| Component | Current or proposed choice |
| --- | --- |
| Backend | C# and ASP.NET Core, hosted by the DevTools application |
| Interface | Nuxt, Nuxt UI, and Tailwind browser UI, launched by DevTools |
| Language model | Locally installed Ollama model; qwen3.5:4b for testing |
| Speech recognition | Whisper.net with a local multilingual Whisper base model |
| Speech synthesis | Native Piper CLI |
| Research | Replaceable web search provider and article-text extraction |

The Nuxt frontend and C# API live in `Modules/AiAssistant` in the Spawacz
DevTools repository and are started, managed, and stopped by the desktop app.

The C# API and Nuxt frontend are the implementation in use; remaining roadmap
items describe future capabilities, not the existing text and local voice
input/output flow.

The search provider is not selected yet. General web search is required, rather
than Wikipedia-only search. Google specifically may require an API or service;
do not depend on scraping its search results pages.

## Milestones

### 1. Text-Only Research Assistant

- [x] Connect the C# backend to the local Ollama service.
- [x] Add a Nuxt browser interface for text questions and answers.
- [x] Host the Nuxt frontend and C# API in the DevTools application.
- [x] Remove the Python dependency from the assistant.
- [x] Send conversation history to Ollama and reopen browser-local saved chats.
- [x] Configure a global system prompt and per-chat style presets.
- [x] Add opt-in local transcript and exact Ollama-request diagnostic logs.
- [x] Configure context size and roll recent turns without deleting saved history.
- [ ] Evaluate local RAG for retrieving relevant older turns with chat isolation,
  deletion-aware indexing, and explicit source references; it complements rather
  than replaces context budgeting. Compare with rolling summaries first.
- [ ] Implement general web search and retrieval of relevant pages.
- [ ] Return source-grounded summaries with clickable source links.
- [ ] Report search, retrieval, and Ollama failures explicitly.

Acceptance: a typed question about turtles produces an answer based on retrieved
web sources, with working source links.

### 2. Local Voice Input

- [x] Select and integrate a compatible local speech recognition engine.
- [x] Add start/stop microphone recording with a 30-second limit.
- [x] Display the recognized transcript for review before submission.
- [x] Report microphone and transcription errors in the interface.
- [x] Add an on-screen press-and-hold push-to-talk button.
- [x] Add an opt-in global push-to-talk hotkey.
- [x] Support Mouse 4 and Mouse 5 as global push-to-talk buttons.
- [x] Add opt-in auto-send for manual recording and push-to-talk.
- [x] Add optional NVIDIA CUDA recognition with visible CPU fallback diagnostics.
- [x] Add opt-in continuous listening and a configurable wake phrase.
- [ ] Improve handling of unclear audio.

Acceptance: a spoken question becomes a visible transcript and follows the
same research flow as a typed question, without uploading audio.

### 3. Local Spoken Answers

- [x] Select and integrate a compatible local speech synthesis engine.
- [x] Play generated speech in the interface.
- [x] Provide a stop-playback control.
- [x] Save answer audio and generate standalone downloadable TTS on a separate page.
- [ ] Keep spoken answers concise, with details and sources on screen.

Acceptance: a spoken question about turtles produces an audible answer, visible
source links, and playback that the user can stop.

### 4. Reliability and Safeguards

- [x] Add desktop assistant Start/Stop and Restart controls.
- [x] Pin the message composer and move diagnostics to a dedicated top tab.
- [ ] Validate tool requests in application code.
- [ ] Restrict tools to web search and page reading.
- [ ] Treat retrieved website content as untrusted data, not instructions.
- [ ] Handle unavailable sources and local model failures explicitly.
- [ ] Verify that speech processing stays local.
- [ ] Test the complete voice-to-research-to-speech flow.

Acceptance: failures are visible rather than disguised as successful answers,
and retrieved content cannot authorize additional tools or actions.

## Privacy and Initial Scope

- Audio, transcription, language-model inference, and speech synthesis stay local.
- Initial setup may require downloading models and dependencies.
- Search queries are sent to the selected external search provider.
- Reading websites requires internet access.
- Process one question at a time.
- Continuous listening is opt-in and limited to an open browser page.
- No arbitrary terminal commands or computer control in the first version.

## Decisions Still Needed

- [ ] Confirm the long-term Ollama model after testing qwen3.5:4b.
- [ ] Evaluate recognition accuracy and the long-term Whisper model choice.
- [ ] Evaluate Piper's Polish and English voices and licensing for the project.
- [ ] General web search provider and any required credentials or costs.
