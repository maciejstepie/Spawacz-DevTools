using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Spawacz_DevTools;

using var handler = new FakeOllama();
using var api = new AssistantApi(Path.GetTempPath(), new OllamaClient(handler), 0);
await api.StartAsync(CancellationToken.None);
using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(api.Address) };

using (HttpResponseMessage response = await client.GetAsync("/api/health"))
{
	response.EnsureSuccessStatusCode();
	using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
	Check(body.RootElement.GetProperty("service").GetString() == "spawacz-assistant", "Backend health identity is incorrect.");
}
using (var probeHandler = new FakeStatusResponses())
using (var monitor = new AssistantStatusMonitor(probeHandler))
{
	Check(await monitor.FrontendAsync(CancellationToken.None), "A responsive frontend was reported offline.");
	Check(await monitor.BackendAsync(CancellationToken.None), "A healthy backend was reported offline.");
	Check(await monitor.OllamaAsync(CancellationToken.None), "A running Ollama was reported offline.");
	probeHandler.Backend = "{\"service\":\"other\"}";
	probeHandler.Ollama = "{\"version\":\"\"}";
	Check(!await monitor.BackendAsync(CancellationToken.None), "An unrelated server was accepted as the backend.");
	Check(!await monitor.OllamaAsync(CancellationToken.None), "An invalid Ollama response was accepted.");
	probeHandler.Ollama = "not json";
	Check(!await monitor.OllamaAsync(CancellationToken.None), "Malformed Ollama data was accepted.");
	probeHandler.Unsuccessful = true;
	Check(!await monitor.FrontendAsync(CancellationToken.None), "An HTTP error was reported as a healthy frontend.");
	probeHandler.Unsuccessful = false;
	probeHandler.FailRequests = true;
	Check(!await monitor.FrontendAsync(CancellationToken.None) && !await monitor.BackendAsync(CancellationToken.None)
		&& !await monitor.OllamaAsync(CancellationToken.None), "Unavailable services were reported online.");
}

using (HttpResponseMessage response = await client.GetAsync("/api/models"))
{
	response.EnsureSuccessStatusCode();
	using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
	JsonElement models = body.RootElement.GetProperty("models");
	Check(models.GetArrayLength() == 1 && models[0].GetString() == "qwen3.5:4b", "Only local completion models should be listed.");
	Check(body.RootElement.GetProperty("default").GetString() == "qwen3.5:4b", "Default model changed.");
}

using (HttpResponseMessage response = await client.PostAsJsonAsync("/api/chat", new { prompt = "Turtles?", model = "qwen3.5:4b" }))
{
	response.EnsureSuccessStatusCode();
	using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
	Check(body.RootElement.GetProperty("answer").GetString() == "Turtles are reptiles.", "Chat answer was not returned.");
	Check(handler.LastPrompt == "Turtles?" && handler.LastModel == "qwen3.5:4b", "Selected model or prompt was not forwarded.");
}

await ExpectStatus("/api/chat", new { prompt = " ", model = "qwen3.5:4b" }, HttpStatusCode.UnprocessableEntity);
await ExpectStatus("/api/chat", new { prompt = new string('x', 4001) }, HttpStatusCode.UnprocessableEntity);
await ExpectStatus("/api/chat", new { prompt = "hello", model = (string)null }, HttpStatusCode.UnprocessableEntity);
await ExpectStatus("/api/chat", new { prompt = string.Concat(Enumerable.Repeat("🐢", 3000)) }, HttpStatusCode.OK);
await ExpectStatus("/api/chat", new { prompt = "hello", model = "remote:cloud" }, HttpStatusCode.BadRequest);
await ExpectStatus("/api/speech", new { text = "hello", language = "de" }, HttpStatusCode.UnprocessableEntity);
await ExpectStatus("/api/speech", new { text = "hello", language = (string)null }, HttpStatusCode.UnprocessableEntity);
await ExpectStatus("/api/speech", new { text = "hello", language = "pl" }, HttpStatusCode.ServiceUnavailable);

using (var invalid = new ByteArrayContent(new byte[44]))
{
	invalid.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
	using HttpResponseMessage response = await client.PostAsync("/api/transcribe?language=pl", invalid);
	Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "Invalid audio was accepted.");
}
using (var valid = new ByteArrayContent(CreateWav(new short[] { 0 }, 16000)))
{
	valid.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
	using HttpResponseMessage response = await client.PostAsync("/api/transcribe?language=pl", valid);
	Check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "A missing recognition model must be reported.");
}
using (var wrongType = new ByteArrayContent(new byte[0]))
{
	using HttpResponseMessage response = await client.PostAsync("/api/transcribe?language=pl", wrongType);
	Check(response.StatusCode == HttpStatusCode.UnsupportedMediaType, "Invalid audio content type was accepted.");
}
using (var wrongLanguage = new ByteArrayContent(CreateWav(new short[] { 0 }, 16000)))
{
	wrongLanguage.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
	using HttpResponseMessage response = await client.PostAsync("/api/transcribe?language=de", wrongLanguage);
	Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "Unsupported recognition language was accepted.");
}

using (var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat"))
{
	request.Headers.Add("Origin", "https://example.com");
	request.Content = JsonContent.Create(new { prompt = "hello" });
	using HttpResponseMessage response = await client.SendAsync(request);
	Check(response.StatusCode == HttpStatusCode.Forbidden, "Foreign browser origin was accepted.");
}
using (var request = new HttpRequestMessage(HttpMethod.Options, "/api/chat"))
{
	request.Headers.Add("Origin", "http://127.0.0.1:21377");
	request.Headers.Add("Access-Control-Request-Method", "POST");
	request.Headers.Add("Access-Control-Request-Headers", "content-type");
	using HttpResponseMessage response = await client.SendAsync(request);
	Check(response.IsSuccessStatusCode && response.Headers.GetValues("Access-Control-Allow-Origin").Contains("http://127.0.0.1:21377"),
		"Frontend preflight was rejected.");
}
using (var request = new HttpRequestMessage(HttpMethod.Get, "/api/models"))
{
	request.Headers.Host = "example.com";
	using HttpResponseMessage response = await client.SendAsync(request);
	Check(response.StatusCode == HttpStatusCode.BadRequest, "Foreign Host header was accepted.");
}

handler.BlockChat = true;
Task<HttpResponseMessage> pending = client.PostAsJsonAsync("/api/chat", new { prompt = "wait" });
await handler.ChatStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
try
{
	using (HttpResponseMessage health = await client.GetAsync("/api/health"))
		Check(health.IsSuccessStatusCode, "Backend health should not depend on a busy Ollama request.");
	await ExpectStatus("/api/speech", new { text = "hello" }, HttpStatusCode.Conflict);
	using var audio = new ByteArrayContent(CreateWav(new short[] { 0 }, 16000));
	audio.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
	using HttpResponseMessage response = await client.PostAsync("/api/transcribe?language=pl", audio);
	Check(response.StatusCode == HttpStatusCode.Conflict, "Recognition bypassed the request lock.");
}
finally { handler.ReleaseChat.TrySetResult(true); }
using (HttpResponseMessage response = await pending) response.EnsureSuccessStatusCode();

handler.ResetChatBlock();
Task<HttpResponseMessage> interrupted = client.PostAsJsonAsync("/api/chat", new { prompt = "wait again" });
await handler.ChatStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
await api.StopAsync().WaitAsync(TimeSpan.FromSeconds(10));
try { using HttpResponseMessage response = await interrupted; }
catch (HttpRequestException) { }
catch (TaskCanceledException) { }

Console.WriteLine("Assistant API tests passed.");

if (Environment.GetEnvironmentVariable("TEST_LOCAL_SPEECH") == "1")
{
	string root = Directory.GetCurrentDirectory();
	var piper = new PiperSpeech(root);
	byte[] generated = await piper.SynthesizeAsync("powiedz coś o żółwiach", "pl", CancellationToken.None);
	byte[] recording = ResamplePiperWav(generated);
	using var localApi = new AssistantApi(root, new OllamaClient(new FakeOllama()), 0);
	await localApi.StartAsync(CancellationToken.None);
	using var localClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(localApi.Address), Timeout = TimeSpan.FromMinutes(5) };
	using var content = new ByteArrayContent(recording);
	content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
	using HttpResponseMessage response = await localClient.PostAsync("/api/transcribe?language=pl", content);
	string json = await response.Content.ReadAsStringAsync();
	if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Recognition failed: " + json);
	using JsonDocument body = JsonDocument.Parse(json);
	string text = body.RootElement.GetProperty("text").GetString();
	Console.WriteLine("Piper/Whisper transcription: " + text);
	Check(text.Contains("powiedz", StringComparison.OrdinalIgnoreCase)
		&& text.Contains("coś", StringComparison.OrdinalIgnoreCase)
		&& text.Contains("żółw", StringComparison.OrdinalIgnoreCase), "Polish speech was not recognized correctly.");
}

static byte[] CreateWav(short[] samples, int sampleRate)
{
	using var stream = new MemoryStream();
	using var writer = new BinaryWriter(stream);
	writer.Write(Encoding.ASCII.GetBytes("RIFF"));
	writer.Write(36 + samples.Length * 2);
	writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
	writer.Write(16); writer.Write((short)1); writer.Write((short)1);
	writer.Write(sampleRate); writer.Write(sampleRate * 2);
	writer.Write((short)2); writer.Write((short)16);
	writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(samples.Length * 2);
	foreach (short sample in samples) writer.Write(sample);
	return stream.ToArray();
}

static byte[] ResamplePiperWav(byte[] wav)
{
	using var reader = new BinaryReader(new MemoryStream(wav));
	Check(Encoding.ASCII.GetString(reader.ReadBytes(4)) == "RIFF", "Invalid Piper WAV.");
	reader.ReadInt32();
	Check(Encoding.ASCII.GetString(reader.ReadBytes(4)) == "WAVE", "Invalid Piper WAV.");
	int rate = 0;
	float[] samples = null;
	short format = 0;
	short bits = 0;
	while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
	{
		string id = Encoding.ASCII.GetString(reader.ReadBytes(4));
		int length = reader.ReadInt32();
		long next = reader.BaseStream.Position + length + (length & 1);
		if (id == "fmt ")
		{
			format = reader.ReadInt16();
			short channels = reader.ReadInt16();
			Check((format == 1 || format == 3) && channels == 1, $"Unsupported Piper WAV format {format}, channels {channels}.");
			rate = reader.ReadInt32();
			reader.ReadInt32(); reader.ReadInt16();
			bits = reader.ReadInt16();
			Check(format == 1 && bits == 16 || format == 3 && bits == 32, "Unsupported Piper WAV sample format.");
		}
		else if (id == "data")
		{
			Check(bits != 0, "Piper WAV format must precede its audio data.");
			samples = new float[length / (bits / 8)];
			for (int i = 0; i < samples.Length; i++)
				samples[i] = format == 3 ? reader.ReadSingle() : reader.ReadInt16() / 32768f;
		}
		reader.BaseStream.Position = next;
	}
	Check(rate > 0 && samples != null && samples.Length > 0, "Piper WAV has no samples.");
	var converted = new short[(int)((long)samples.Length * 16000 / rate)];
	for (int i = 0; i < converted.Length; i++)
	{
		double position = (double)i * rate / 16000;
		int index = (int)position;
		int next = Math.Min(index + 1, samples.Length - 1);
		double sample = samples[index] + (samples[next] - samples[index]) * (position - index);
		converted[i] = (short)(Math.Clamp(sample, -1, 1) * 32767);
	}
	return CreateWav(converted, 16000);
}

async Task ExpectStatus<T>(string path, T body, HttpStatusCode expected)
{
	using HttpResponseMessage response = await client.PostAsJsonAsync(path, body);
	Check(response.StatusCode == expected, $"{path}: expected {(int)expected}, got {(int)response.StatusCode}.");
}

static void Check(bool condition, string message)
{
	if (!condition) throw new InvalidOperationException(message);
}

internal sealed class FakeOllama : HttpMessageHandler
{
	public string LastPrompt { get; private set; }
	public string LastModel { get; private set; }
	public bool BlockChat { get; set; }
	public TaskCompletionSource<bool> ChatStarted { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
	public TaskCompletionSource<bool> ReleaseChat { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

	public void ResetChatBlock()
	{
		ChatStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
		ReleaseChat = new(TaskCreationOptions.RunContinuationsAsynchronously);
		BlockChat = true;
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		if (request.RequestUri.AbsolutePath == "/api/tags")
			return JsonResponse("{\"models\":[{\"name\":\"qwen3.5:4b\"},{\"name\":\"remote:cloud\"},{\"name\":\"proxy\",\"remote_host\":\"example.com\"},{\"name\":\"embed\",\"capabilities\":[\"embedding\"]}]}");
		if (request.RequestUri.AbsolutePath != "/api/chat") throw new InvalidOperationException("Unexpected Ollama endpoint.");
		using JsonDocument body = JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
		LastModel = body.RootElement.GetProperty("model").GetString();
		LastPrompt = body.RootElement.GetProperty("messages")[0].GetProperty("content").GetString();
		CheckChatOptions(body.RootElement);
		if (BlockChat)
		{
			ChatStarted.TrySetResult(true);
			await ReleaseChat.Task.WaitAsync(cancellationToken);
		}
		return JsonResponse("{\"message\":{\"content\":\"Turtles are reptiles.\"}}");
	}

	private static void CheckChatOptions(JsonElement body)
	{
		if (body.GetProperty("stream").GetBoolean() || body.GetProperty("think").GetBoolean()
			|| body.GetProperty("options").GetProperty("num_ctx").GetInt32() != 8192)
			throw new InvalidOperationException("Ollama chat options changed.");
	}

	private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
	{
		Content = new StringContent(json, Encoding.UTF8, "application/json")
	};
}

internal sealed class FakeStatusResponses : HttpMessageHandler
{
	public string Backend { get; set; } = "{\"service\":\"spawacz-assistant\"}";
	public string Ollama { get; set; } = "{\"version\":\"0.1\"}";
	public bool FailRequests { get; set; }
	public bool Unsuccessful { get; set; }

	protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		if (FailRequests) throw new HttpRequestException("Service unavailable.");
		string body = request.RequestUri.AbsolutePath switch
		{
			"/" => "frontend",
			"/api/health" => Backend,
			"/api/version" => Ollama,
			_ => throw new InvalidOperationException("Unexpected status endpoint.")
		};
		return Task.FromResult(new HttpResponseMessage(Unsuccessful ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK) { Content = new StringContent(body) });
	}
}
