using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Spawacz_DevTools
{
	internal sealed class AssistantApi : IDisposable
	{
		private readonly OllamaClient _ollama;
		private readonly PiperSpeech _speech;
		private readonly SpeechRecognition _recognition;
		private readonly int _port;
		private readonly int _frontendPort;
		private readonly AssistantVoiceOptions _voiceOptions;
		private readonly AssistantHotkeySignal _hotkeys;
		private readonly AssistantChatOptions _chatOptions;
		private readonly AssistantDiagnostics _diagnostics;
		private readonly AssistantLogBuffer _logs;
		private readonly StoryKnowledge _storyKnowledge;
		private readonly SemaphoreSlim _requestLock = new SemaphoreSlim(1, 1);
		private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);
		private WebApplication _app;

		public AssistantApi(string baseDirectory, OllamaClient ollama = null, int port = 21378, int frontendPort = 21377,
			AssistantVoiceOptions voiceOptions = null, AssistantHotkeySignal hotkeys = null,
			AssistantChatOptions chatOptions = null, AssistantDiagnostics diagnostics = null, AssistantLogBuffer logs = null)
		{
			_speech = new PiperSpeech(baseDirectory);
			_storyKnowledge = new StoryKnowledge(baseDirectory);
			_recognition = new SpeechRecognition(baseDirectory);
			_ollama = ollama ?? new OllamaClient();
			_port = port;
			_frontendPort = frontendPort;
			_voiceOptions = voiceOptions ?? new AssistantVoiceOptions();
			_hotkeys = hotkeys ?? new AssistantHotkeySignal();
			_chatOptions = chatOptions ?? new AssistantChatOptions();
			if (!AssistantChatOptions.Presets.ContainsKey(_chatOptions.Preset) || _chatOptions.SystemPrompt == null
				|| _chatOptions.SystemPrompt.Length > 4000)
				throw new ArgumentException("Invalid assistant chat settings.", nameof(chatOptions));
			_diagnostics = diagnostics ?? new AssistantDiagnostics(_chatOptions.DiagnosticLogging);
			_logs = logs;
		}

		public bool IsRunning => Volatile.Read(ref _app) != null;
		public string Address
		{
			get
			{
				WebApplication app = Volatile.Read(ref _app);
				return app == null ? null : System.Linq.Enumerable.Single(app.Urls);
			}
		}

		public async Task StartAsync(CancellationToken cancellationToken)
		{
			await _lifecycle.WaitAsync(cancellationToken).ConfigureAwait(false);
			try
			{
				if (_app == null) await StartCoreAsync(cancellationToken).ConfigureAwait(false);
			}
			finally { _lifecycle.Release(); }
		}

		private async Task StartCoreAsync(CancellationToken cancellationToken)
		{
			var builder = WebApplication.CreateSlimBuilder();
			builder.Logging.ClearProviders();
			builder.Logging.AddDebug();
			if (_logs != null)
			{
				builder.Logging.AddProvider(_logs);
				builder.Logging.AddFilter<AssistantLogBuffer>("Microsoft", LogLevel.Warning);
			}
			builder.WebHost.ConfigureKestrel(options =>
			{
				options.Listen(IPAddress.Loopback, _port);
				options.Limits.MaxRequestBodySize = 960044;
			});
			var app = builder.Build();
			app.Use(async (context, next) =>
			{
				string host = context.Request.Host.Host;
				if (!string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) && host != "127.0.0.1")
				{
					context.Response.StatusCode = StatusCodes.Status400BadRequest;
					return;
				}
				string origin = context.Request.Headers.Origin.ToString();
				bool allowedOrigin = origin == $"http://127.0.0.1:{_frontendPort}" || origin == $"http://localhost:{_frontendPort}"
					|| origin == "http://127.0.0.1:21378" || origin == "http://localhost:21378";
				if (!string.IsNullOrEmpty(origin) && !allowedOrigin)
				{
					context.Response.StatusCode = StatusCodes.Status403Forbidden;
					await context.Response.WriteAsJsonAsync(new { detail = "Origin not allowed." });
					return;
				}
				context.Response.Headers["X-Content-Type-Options"] = "nosniff";
				context.Response.Headers["Content-Security-Policy"] = "default-src 'self'; frame-ancestors 'none'";
				if (allowedOrigin)
				{
					context.Response.Headers.AccessControlAllowOrigin = origin;
					context.Response.Headers.Vary = "Origin";
				}
				if (HttpMethods.IsOptions(context.Request.Method))
				{
					context.Response.Headers.AccessControlAllowMethods = "GET, POST";
					context.Response.Headers.AccessControlAllowHeaders = "Content-Type";
					context.Response.StatusCode = StatusCodes.Status204NoContent;
					return;
				}
				await next();
			});
			app.MapGet("/api/health", () => Results.Json(new { service = "spawacz-assistant" }));
			app.MapGet("/api/recognition-runtime", () => Results.Json(SpeechRecognition.RuntimeStatus()));
			app.MapGet("/api/recognition-models", () => Results.Json(new
			{
				models = new[]
				{
					new { id = "base", available = _recognition.IsModelAvailable("base") },
					new { id = "small", available = _recognition.IsModelAvailable("small") }
				}
			}));
			app.MapGet("/api/chat-settings", () => Results.Json(new
			{
				systemPrompt = _chatOptions.SystemPrompt,
				preset = _chatOptions.Preset,
				presets = AssistantChatOptions.Presets.Keys,
				diagnosticLogging = _diagnostics.Enabled,
				storyScenarios = StoryKnowledge.Scenarios
			}));
			app.MapGet("/api/story-packs", () =>
			{
				try { return Results.Json(new { packs = _storyKnowledge.GetPacks() }); }
				catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
				{
					app.Logger.LogWarning(ex, "Story packs could not be loaded");
					return Error(StatusCodes.Status503ServiceUnavailable, "Could not load story packs: " + ex.Message);
				}
			});
			app.MapGet("/api/diagnostics", () => Results.Json(_diagnostics.Snapshot()));
			app.MapPost("/api/diagnostics/clear", () =>
			{
				try { _diagnostics.Clear(); return Results.Ok(); }
				catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
				{
					app.Logger.LogError(ex, "Could not clear assistant diagnostics");
					return Error(StatusCodes.Status500InternalServerError, "Could not clear diagnostic logs: " + ex.Message);
				}
			});
			app.MapGet("/api/voice-settings", () => Results.Json(new
			{
				continuousListening = _voiceOptions.ContinuousListening,
				wakeWordEnabled = _voiceOptions.WakeWordEnabled,
				wakeWord = _voiceOptions.WakeWord,
				globalHotkeyEnabled = _voiceOptions.GlobalHotkeyEnabled,
				globalHotkeyAvailable = _hotkeys.Available,
				globalHotkey = _voiceOptions.GlobalHotkey
			}));
			app.MapGet("/api/hotkey-events", async (HttpContext context) =>
			{
				string origin = context.Request.Headers.Origin.ToString();
				if (origin != $"http://127.0.0.1:{_frontendPort}" && origin != $"http://localhost:{_frontendPort}")
				{
					context.Response.StatusCode = StatusCodes.Status403Forbidden;
					return;
				}
				var reader = _hotkeys.Subscribe();
				if (reader == null)
				{
					context.Response.StatusCode = StatusCodes.Status409Conflict;
					return;
				}
				context.Response.ContentType = "text/event-stream";
				context.Response.Headers.CacheControl = "no-store";
				using var stop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
				try
				{
					await context.Response.WriteAsync(": connected\n\n", stop.Token);
					await context.Response.Body.FlushAsync(stop.Token);
					await foreach (bool pressed in reader.ReadAllAsync(stop.Token))
					{
						await context.Response.WriteAsync(pressed ? "data: down\n\n" : "data: up\n\n", stop.Token);
						await context.Response.Body.FlushAsync(stop.Token);
					}
				}
				catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
				finally { _hotkeys.Unsubscribe(reader); }
			});
			app.MapGet("/api/models", async (HttpContext context) =>
			{
				using var requestStop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
				try
				{
					return Results.Json(new { models = await _ollama.ListModelsAsync(requestStop.Token), @default = OllamaClient.DefaultModel });
				}
				catch (Exception ex) when (IsOllamaError(ex, requestStop.Token))
				{
					app.Logger.LogWarning(ex, "Ollama model listing failed");
					return Error(StatusCodes.Status502BadGateway, "Ollama error: " + ex.Message);
				}
			});
			app.MapPost("/api/chat", async (HttpContext context) =>
			{
				if (!context.Request.HasJsonContentType())
					return Error(StatusCodes.Status415UnsupportedMediaType, "Content-Type must be application/json.");
				using var requestStop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
				Question request;
				try { request = await context.Request.ReadFromJsonAsync<Question>(requestStop.Token); }
				catch (JsonException) { return Error(StatusCodes.Status422UnprocessableEntity, "Invalid question."); }
				if (request == null || !ValidText(request.Model, 256))
					return Error(StatusCodes.Status422UnprocessableEntity, "Enter a valid question and model.");
				if (request.Messages != null && request.Prompt != null)
					return Error(StatusCodes.Status422UnprocessableEntity, "Send messages or a prompt, not both.");
				var messages = request.Messages ?? (ValidText(request.Prompt, 4000)
					? new List<AssistantChatMessage> { new AssistantChatMessage { Role = "user", Content = request.Prompt } } : null);
				string systemPrompt = request.SystemPrompt ?? _chatOptions.SystemPrompt;
				string preset = request.Preset ?? _chatOptions.Preset;
				if (systemPrompt.Length > 4000 || !AssistantChatOptions.Presets.ContainsKey(preset))
					return Error(StatusCodes.Status422UnprocessableEntity, "Choose a valid preset and a system prompt up to 4,000 characters.");
				if (request.ContextTokens != 8192 && request.ContextTokens != 16384 && request.ContextTokens != 32768
					&& request.ContextTokens != 65536 && request.ContextTokens != 131072)
					return Error(StatusCodes.Status422UnprocessableEntity, "Choose a supported context size.");
				if (request.StoryMode != null && request.StoryMode != "lost-hatch" && request.StoryMode != "story")
					return Error(StatusCodes.Status422UnprocessableEntity, "Choose a valid story mode.");
				if ((request.StoryMode == "lost-hatch" && !StoryKnowledge.IsSupportedEpisode(request.StoryEpisode))
					|| (request.StoryMode != "lost-hatch" && request.StoryEpisode != null))
					return Error(StatusCodes.Status422UnprocessableEntity, "Choose a supported story episode with story mode enabled.");
				bool characterStory = request.StoryMode == "story";
				if (!characterStory && (request.StoryPack != null || request.StoryCheckpoint != null
					|| request.StoryPlayer != null || request.StorySpeaker != null || request.StorySituation != null))
					return Error(StatusCodes.Status422UnprocessableEntity, "Enable story mode before choosing a world or characters.");
				int characterBudget = request.ContextTokens - 2048 - Encoding.UTF8.GetByteCount(systemPrompt) - 512
					- (request.StoryMode == null ? 0 : StoryKnowledge.ContextReserve);
				if (!ValidMessages(messages, characterBudget))
					return Error(StatusCodes.Status422UnprocessableEntity, "Send alternating user/assistant messages ending in a question, up to 61 messages within the selected context budget.");
				var outgoing = new List<AssistantChatMessage>(messages);
				string composed = AssistantChatOptions.ComposePrompt(systemPrompt, preset);
				if (request.StoryMode != null)
				{
					try
					{
						string story = characterStory
							? _storyKnowledge.BuildCharacterContext(request.StoryPack, request.StoryCheckpoint, request.StoryPlayer, request.StorySpeaker, request.StorySituation)
							: _storyKnowledge.BuildContext(messages[messages.Count - 1].Content, request.StoryEpisode);
						if (Encoding.UTF8.GetByteCount(story) > StoryKnowledge.ContextReserve)
							return Error(StatusCodes.Status422UnprocessableEntity, "Story context exceeds its reserved budget.");
						composed = string.IsNullOrEmpty(composed) ? story : composed + "\n\n" + story;
					}
					catch (ArgumentException ex)
					{
						return Error(StatusCodes.Status422UnprocessableEntity, ex.Message);
					}
					catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
					{
						app.Logger.LogWarning(ex, "Story pack could not be loaded");
						return Error(StatusCodes.Status503ServiceUnavailable, "Could not load the story pack: " + ex.Message);
					}
				}
				if (composed.Length > 0) outgoing.Insert(0, new AssistantChatMessage { Role = "system", Content = composed });
				var payload = new OllamaChatRequest { Model = request.Model, Messages = outgoing, ContextTokens = request.ContextTokens };
				if (!await _requestLock.WaitAsync(0, requestStop.Token))
					return Error(StatusCodes.Status409Conflict, "Another request is being processed.");
				string requestId = Guid.NewGuid().ToString("N");
				try
				{
					string model = request.Model;
					if (!(await _ollama.ListModelsAsync(requestStop.Token)).Contains(model))
						return Error(StatusCodes.Status400BadRequest, "Choose an installed local model.");
					_diagnostics.Record("ollama.request", requestId, payload);
					string answer = await _ollama.AskAsync(payload, requestStop.Token);
					_diagnostics.Record("ollama.response", requestId, new { model, answer });
					return Results.Json(new { answer });
				}
				catch (Exception ex) when (IsOllamaError(ex, requestStop.Token))
				{
					app.Logger.LogWarning(ex, "Ollama request failed");
					_diagnostics.Record("ollama.error", requestId, new { error = ex.Message });
					return Error(StatusCodes.Status502BadGateway, "Ollama error: " + ex.Message);
				}
				finally { _requestLock.Release(); }
			});
			app.MapPost("/api/speech", async (HttpContext context) =>
			{
				if (!context.Request.HasJsonContentType())
					return Error(StatusCodes.Status415UnsupportedMediaType, "Content-Type must be application/json.");
				using var requestStop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
				SpeechRequest request;
				try { request = await context.Request.ReadFromJsonAsync<SpeechRequest>(requestStop.Token); }
				catch (JsonException) { return Error(StatusCodes.Status422UnprocessableEntity, "Invalid speech request."); }
				if (request == null || !ValidText(request.Text, 8000)
					|| request.Language != "pl" && request.Language != "en")
					return Error(StatusCodes.Status422UnprocessableEntity, "Enter valid text and voice language.");
				if (!await _requestLock.WaitAsync(0, requestStop.Token))
					return Error(StatusCodes.Status409Conflict, "Another request is being processed.");
				try
				{
					byte[] audio = await _speech.SynthesizeAsync(request.Text, request.Language, requestStop.Token);
					return Results.File(audio, "audio/wav");
				}
				catch (FileNotFoundException ex)
				{
					app.Logger.LogWarning(ex, "Speech setup missing");
					return Error(StatusCodes.Status503ServiceUnavailable, ex.Message);
				}
				catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception)
				{
					app.Logger.LogError(ex, "Speech generation failed");
					return Error(StatusCodes.Status502BadGateway, "Speech generation failed. " + ex.Message);
				}
				finally { _requestLock.Release(); }
			});
			app.MapPost("/api/transcribe", async (HttpContext context) =>
			{
				if (!string.Equals(context.Request.ContentType, "audio/wav", StringComparison.OrdinalIgnoreCase))
					return Error(StatusCodes.Status415UnsupportedMediaType, "Content-Type must be audio/wav.");
				string language = context.Request.Query["language"].ToString();
				if (language != "pl" && language != "en")
					return Error(StatusCodes.Status422UnprocessableEntity, "Choose Polish or English.");
				string model = context.Request.Query["model"].ToString();
				if (model.Length == 0) model = "base";
				if (!SpeechRecognition.IsSupportedModel(model))
					return Error(StatusCodes.Status422UnprocessableEntity, "Choose a supported Whisper model.");
				using var requestStop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
				if (!await _requestLock.WaitAsync(0, requestStop.Token))
					return Error(StatusCodes.Status409Conflict, "Another request is being processed.");
				string requestId = Guid.NewGuid().ToString("N");
				try
				{
					using var buffer = new MemoryStream();
					await context.Request.Body.CopyToAsync(buffer, requestStop.Token);
					byte[] audio = buffer.ToArray();
					if (!ValidRecording(audio))
						return Error(StatusCodes.Status422UnprocessableEntity, "Recording must be 16 kHz mono 16-bit PCM WAV, up to 30 seconds.");
					_diagnostics.Record("whisper.recording", requestId, new { language, bytes = audio.Length, model = "ggml-" + model + ".bin" });
					string text = await _recognition.TranscribeAsync(audio, language, model, requestStop.Token);
					_diagnostics.Record("whisper.transcript", requestId, new { language, model, text });
					return Results.Json(new { text, runtime = SpeechRecognition.RuntimeStatus() });
				}
				catch (FileNotFoundException ex)
				{
					app.Logger.LogWarning(ex, "Speech recognition setup missing");
					_diagnostics.Record("whisper.error", requestId, new { error = ex.Message });
					return Error(StatusCodes.Status503ServiceUnavailable, ex.Message);
				}
				catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is DllNotFoundException || ex is ArgumentException)
				{
					app.Logger.LogError(ex, "Speech recognition failed");
					_diagnostics.Record("whisper.error", requestId, new { error = ex.Message });
					return Error(StatusCodes.Status502BadGateway, "Speech recognition failed. " + ex.Message);
				}
				finally { _requestLock.Release(); }
			});

			try
			{
				await app.StartAsync(cancellationToken).ConfigureAwait(false);
				Volatile.Write(ref _app, app);
			}
			catch
			{
				await app.DisposeAsync().ConfigureAwait(false);
				throw;
			}
		}

		private static bool IsOllamaError(Exception ex, CancellationToken token)
			=> ex is HttpRequestException || ex is JsonException || ex is InvalidDataException
				|| ex is OperationCanceledException && !token.IsCancellationRequested;

		private static IResult Error(int status, string detail) => Results.Json(new { detail }, statusCode: status);

		private static bool ValidRecording(byte[] audio)
		{
			return audio.Length > 44 && audio.Length <= 960044 && (audio.Length - 44) % 2 == 0
				&& Encoding.ASCII.GetString(audio, 0, 4) == "RIFF"
				&& BitConverter.ToUInt32(audio, 4) == audio.Length - 8
				&& Encoding.ASCII.GetString(audio, 8, 8) == "WAVEfmt "
				&& BitConverter.ToUInt32(audio, 16) == 16 && BitConverter.ToUInt16(audio, 20) == 1
				&& BitConverter.ToUInt16(audio, 22) == 1 && BitConverter.ToUInt32(audio, 24) == 16000
				&& BitConverter.ToUInt32(audio, 28) == 32000 && BitConverter.ToUInt16(audio, 32) == 2
				&& BitConverter.ToUInt16(audio, 34) == 16 && Encoding.ASCII.GetString(audio, 36, 4) == "data"
				&& BitConverter.ToUInt32(audio, 40) == audio.Length - 44;
		}

		private static bool ValidText(string value, int maximumLength)
		{
			if (string.IsNullOrWhiteSpace(value)) return false;
			int length = 0;
			foreach (Rune rune in value.EnumerateRunes())
				if (++length > maximumLength) return false;
			return true;
		}

		public async Task StopAsync()
		{
			await _lifecycle.WaitAsync().ConfigureAwait(false);
			try
			{
				WebApplication app = _app;
				Volatile.Write(ref _app, null);
				if (app == null) return;
				try { await app.StopAsync().ConfigureAwait(false); }
				finally { await app.DisposeAsync().ConfigureAwait(false); }
			}
			finally { _lifecycle.Release(); }
		}

		public void Dispose()
		{
			StopAsync().GetAwaiter().GetResult();
			_ollama.Dispose();
			_requestLock.Dispose();
		}

		private sealed class Question
		{
			public string Prompt { get; set; }
			public List<AssistantChatMessage> Messages { get; set; }
			public string SystemPrompt { get; set; }
			public string Preset { get; set; }
			public string Model { get; set; } = OllamaClient.DefaultModel;
			public int ContextTokens { get; set; } = 16384;
			public string StoryMode { get; set; }
			public string StoryEpisode { get; set; }
			public string StoryPack { get; set; }
			public string StoryCheckpoint { get; set; }
			public string StoryPlayer { get; set; }
			public string StorySpeaker { get; set; }
			public string StorySituation { get; set; }
		}

		private static bool ValidMessages(List<AssistantChatMessage> messages, int characterBudget)
		{
			if (messages == null || messages.Count == 0 || messages.Count > 61 || messages.Count % 2 == 0) return false;
			int total = 0;
			for (int i = 0; i < messages.Count; i++)
			{
				AssistantChatMessage message = messages[i];
				string role = i % 2 == 0 ? "user" : "assistant";
				if (message == null || message.Role != role || !ValidText(message.Content, role == "user" ? 4000 : characterBudget)) return false;
				total += Encoding.UTF8.GetByteCount(message.Content);
			}
			return total <= characterBudget;
		}

		private sealed class SpeechRequest
		{
			public string Text { get; set; }
			public string Language { get; set; } = "pl";
		}
	}
}
