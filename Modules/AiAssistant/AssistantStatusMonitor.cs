using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Spawacz_DevTools
{
	internal sealed class AssistantStatusMonitor : IDisposable
	{
		private readonly HttpClient _client;
		private readonly string _frontendAddress;

		public AssistantStatusMonitor(HttpMessageHandler handler = null, int frontendPort = 21377)
		{
			_frontendAddress = $"http://127.0.0.1:{frontendPort}/";
			_client = new HttpClient(handler ?? new HttpClientHandler { UseProxy = false })
			{
				Timeout = TimeSpan.FromSeconds(2)
			};
		}

		public Task<bool> FrontendAsync(CancellationToken cancellationToken)
			=> CheckAsync(_frontendAddress, null, null, cancellationToken);

		public Task<bool> BackendAsync(CancellationToken cancellationToken)
			=> CheckAsync("http://127.0.0.1:21378/api/health", "service", "spawacz-assistant", cancellationToken);

		public Task<bool> OllamaAsync(CancellationToken cancellationToken)
			=> CheckAsync("http://127.0.0.1:11434/api/version", "version", null, cancellationToken);

		private async Task<bool> CheckAsync(string address, string property, string expected, CancellationToken cancellationToken)
		{
			try
			{
				using HttpResponseMessage response = await _client.GetAsync(address, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
				if (!response.IsSuccessStatusCode) return false;
				if (property == null) return true;
				using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
				timeout.CancelAfter(TimeSpan.FromSeconds(2));
				using JsonDocument body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(timeout.Token), cancellationToken: timeout.Token);
				return body.RootElement.ValueKind == JsonValueKind.Object
					&& body.RootElement.TryGetProperty(property, out JsonElement value)
					&& value.ValueKind == JsonValueKind.String
					&& (expected == null ? !string.IsNullOrWhiteSpace(value.GetString()) : value.GetString() == expected);
			}
			catch (HttpRequestException) { return false; }
			catch (System.IO.IOException) { return false; }
			catch (JsonException) { return false; }
			catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return false; }
		}

		public void Dispose() => _client.Dispose();
	}
}
