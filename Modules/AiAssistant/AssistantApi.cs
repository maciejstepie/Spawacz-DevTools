using System;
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
		private readonly SemaphoreSlim _requestLock = new SemaphoreSlim(1, 1);
		private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);
		private WebApplication _app;

		public AssistantApi(string baseDirectory, OllamaClient ollama = null, int port = 21378)
		{
			_speech = new PiperSpeech(baseDirectory);
			_recognition = new SpeechRecognition(baseDirectory);
			_ollama = ollama ?? new OllamaClient();
			_port = port;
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
				bool allowedOrigin = origin == "http://127.0.0.1:21377" || origin == "http://localhost:21377"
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
				if (request == null || !ValidText(request.Prompt, 4000) || !ValidText(request.Model, 256))
					return Error(StatusCodes.Status422UnprocessableEntity, "Enter a valid question and model.");
				if (!await _requestLock.WaitAsync(0, requestStop.Token))
					return Error(StatusCodes.Status409Conflict, "Another request is being processed.");
				try
				{
					string model = request.Model;
					if (!(await _ollama.ListModelsAsync(requestStop.Token)).Contains(model))
						return Error(StatusCodes.Status400BadRequest, "Choose an installed local model.");
					return Results.Json(new { answer = await _ollama.AskAsync(model, request.Prompt, requestStop.Token) });
				}
				catch (Exception ex) when (IsOllamaError(ex, requestStop.Token))
				{
					app.Logger.LogWarning(ex, "Ollama request failed");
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
				using var requestStop = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted, app.Lifetime.ApplicationStopping);
				if (!await _requestLock.WaitAsync(0, requestStop.Token))
					return Error(StatusCodes.Status409Conflict, "Another request is being processed.");
				try
				{
					using var buffer = new MemoryStream();
					await context.Request.Body.CopyToAsync(buffer, requestStop.Token);
					byte[] audio = buffer.ToArray();
					if (!ValidRecording(audio))
						return Error(StatusCodes.Status422UnprocessableEntity, "Recording must be 16 kHz mono 16-bit PCM WAV, up to 30 seconds.");
					return Results.Json(new { text = await _recognition.TranscribeAsync(audio, language, requestStop.Token) });
				}
				catch (FileNotFoundException ex)
				{
					app.Logger.LogWarning(ex, "Speech recognition setup missing");
					return Error(StatusCodes.Status503ServiceUnavailable, ex.Message);
				}
				catch (Exception ex) when (ex is IOException || ex is InvalidOperationException || ex is DllNotFoundException || ex is ArgumentException)
				{
					app.Logger.LogError(ex, "Speech recognition failed");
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
			public string Model { get; set; } = OllamaClient.DefaultModel;
		}

		private sealed class SpeechRequest
		{
			public string Text { get; set; }
			public string Language { get; set; } = "pl";
		}
	}
}
