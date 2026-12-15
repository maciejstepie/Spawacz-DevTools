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
the multilingual Whisper base model. The current interface uses start/stop
recording, not press-and-hold push-to-talk; transcriptions must be submitted
by the user. Web research is not implemented.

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
- [ ] Add press-and-hold push-to-talk and improve handling of unclear audio.

Acceptance: a spoken question becomes a visible transcript and follows the
same research flow as a typed question, without uploading audio.

### 3. Local Spoken Answers

- [x] Select and integrate a compatible local speech synthesis engine.
- [x] Play generated speech in the interface.
- [x] Provide a stop-playback control.
- [ ] Keep spoken answers concise, with details and sources on screen.

Acceptance: a spoken question about turtles produces an audible answer, visible
source links, and playback that the user can stop.

### 4. Reliability and Safeguards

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
- No wake word, always-on listening, arbitrary terminal commands, or computer
  control in the first version.

## Decisions Still Needed

- [ ] Confirm the long-term Ollama model after testing qwen3.5:4b.
- [ ] Evaluate recognition accuracy and the long-term Whisper model choice.
- [ ] Evaluate Piper's Polish and English voices and licensing for the project.
- [ ] General web search provider and any required credentials or costs.
