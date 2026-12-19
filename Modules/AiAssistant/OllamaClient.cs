using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Spawacz_DevTools
{
	internal sealed class OllamaClient : IDisposable
	{
		public const string DefaultModel = "qwen3.5:4b";
		private readonly HttpClient _client;

		public OllamaClient(HttpMessageHandler handler = null)
		{
			_client = new HttpClient(handler ?? new HttpClientHandler { UseProxy = false })
			{
				BaseAddress = new Uri("http://127.0.0.1:11434"),
				Timeout = TimeSpan.FromMinutes(5)
			};
		}

		public async Task<List<string>> ListModelsAsync(CancellationToken cancellationToken)
		{
			using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			timeout.CancelAfter(TimeSpan.FromSeconds(10));
			using HttpResponseMessage response = await _client.GetAsync("/api/tags", timeout.Token);
			response.EnsureSuccessStatusCode();
			using JsonDocument data = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(timeout.Token), cancellationToken: timeout.Token);
			if (!data.RootElement.TryGetProperty("models", out JsonElement models) || models.ValueKind != JsonValueKind.Array)
				throw new InvalidDataException("Ollama returned an invalid model list.");
			var local = new List<string>();
			foreach (JsonElement entry in models.EnumerateArray())
			{
				if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("name", out JsonElement nameElement)
					|| nameElement.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(nameElement.GetString()))
					throw new InvalidDataException("Ollama returned an invalid model entry.");
				string name = nameElement.GetString();
				if (HasValue(entry, "remote_model") || HasValue(entry, "remote_host")
					|| name.EndsWith(":cloud", StringComparison.OrdinalIgnoreCase)) continue;
				if (entry.TryGetProperty("capabilities", out JsonElement capabilities) && capabilities.ValueKind != JsonValueKind.Null)
				{
					if (capabilities.ValueKind != JsonValueKind.Array)
						throw new InvalidDataException("Ollama returned invalid model capabilities.");
					bool completion = false;
					foreach (JsonElement capability in capabilities.EnumerateArray())
					{
						if (capability.ValueKind != JsonValueKind.String)
							throw new InvalidDataException("Ollama returned invalid model capabilities.");
						if (capability.GetString() == "completion") completion = true;
					}
					if (!completion) continue;
				}
				local.Add(name);
			}
			return local;
		}

		private static bool HasValue(JsonElement entry, string name)
		{
			if (!entry.TryGetProperty(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null) return false;
			if (value.ValueKind != JsonValueKind.String)
				throw new InvalidDataException("Ollama returned invalid remote model information.");
			return !string.IsNullOrEmpty(value.GetString());
		}

		public async Task<string> AskAsync(OllamaChatRequest request, CancellationToken cancellationToken)
		{
			using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/chat", request, cancellationToken);
			response.EnsureSuccessStatusCode();
			ChatResponse answer = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken: cancellationToken);
			if (string.IsNullOrWhiteSpace(answer?.Message?.Content))
				throw new InvalidDataException("Ollama returned an empty answer.");
			return answer.Message.Content;
		}

		public void Dispose() => _client.Dispose();

		private sealed class ChatResponse
		{
			[JsonPropertyName("message")]
			public ChatResponseMessage Message { get; set; }
		}

		private sealed class ChatResponseMessage
		{
			[JsonPropertyName("content")]
			public string Content { get; set; }
		}
	}

	internal sealed class AssistantChatMessage
	{
		public string Role { get; set; }
		public string Content { get; set; }
	}

	internal sealed class OllamaChatRequest
	{
		public string Model { get; init; }
		public List<AssistantChatMessage> Messages { get; init; }
		public bool Stream => false;
		public bool Think => false;
		[JsonIgnore]
		public int ContextTokens { get; init; } = 16384;
		public OllamaChatGenerationOptions Options => new() { ContextSize = ContextTokens };
	}

	internal readonly struct OllamaChatGenerationOptions
	{
		[JsonPropertyName("num_ctx")]
		public int ContextSize { get; init; }
		[JsonPropertyName("num_predict")]
		public int MaximumOutputTokens => 2048;
	}
}
