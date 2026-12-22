using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Spawacz_DevTools;

SpeechRecognition.ConfigureRuntime(Environment.GetEnvironmentVariable("TEST_WHISPER_CUDA") == "1");
{
	var logs = new AssistantLogBuffer();
	ILogger logger = logs.CreateLogger("test");
	logger.LogWarning(new InvalidOperationException("test failure"), "Backend warning");
	Check(logs.Snapshot().Contains("Backend warning") && logs.Snapshot().Contains("test failure"),
		"Backend warning or exception was not captured.");
	logs.Append(new string('x', 70000));
	Check(logs.Snapshot().Length == 64000 && logs.Snapshot().EndsWith(Environment.NewLine),
		"Backend logs were not bounded.");
}
{
	var logs = new AssistantLogBuffer();
	using var logApi = new AssistantApi(Path.GetTempPath(), new OllamaClient(new FailingOllama()), 0, logs: logs);
	await logApi.StartAsync(CancellationToken.None);
	using var logClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(logApi.Address) };
	using HttpResponseMessage response = await logClient.GetAsync("/api/models");
	Check(response.StatusCode == HttpStatusCode.BadGateway && logs.Snapshot().Contains("Ollama model listing failed"),
		"Backend did not capture an Ollama failure.");
	await logApi.StopAsync();
	await logApi.StartAsync(CancellationToken.None);
	using var restartedClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(logApi.Address) };
	using HttpResponseMessage restartedResponse = await restartedClient.GetAsync("/api/models");
	Check(restartedResponse.StatusCode == HttpStatusCode.BadGateway &&
		logs.Snapshot().Split("Ollama model listing failed").Length == 3,
		"Backend logs did not continue after restart.");
}
using var handler = new FakeOllama();
using var api = new AssistantApi(Path.GetTempPath(), new OllamaClient(handler), 0);
await api.StartAsync(CancellationToken.None);
using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(api.Address) };

{
	var signal = new AssistantHotkeySignal();
	signal.SetAvailable(true);
	var options = new AssistantVoiceOptions { GlobalHotkeyEnabled = true, GlobalHotkey = "Ctrl+Shift+F9", ContinuousListening = true, WakeWordEnabled = true, WakeWord = "hej asystencie" };
	using var hotkeyApi = new AssistantApi(Path.GetTempPath(), new OllamaClient(new FakeOllama()), 0, 24002, options, signal);
	await hotkeyApi.StartAsync(CancellationToken.None);
	using var hotkeyClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(hotkeyApi.Address), Timeout = TimeSpan.FromSeconds(10) };
	using (HttpResponseMessage settings = await hotkeyClient.GetAsync("/api/voice-settings"))
	{
		using JsonDocument body = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
		Check(body.RootElement.GetProperty("globalHotkeyAvailable").GetBoolean() && body.RootElement.GetProperty("continuousListening").GetBoolean()
			&& body.RootElement.GetProperty("wakeWord").GetString() == "hej asystencie", "Voice settings were not returned.");
	}
	using (HttpResponseMessage noOrigin = await hotkeyClient.GetAsync("/api/hotkey-events", HttpCompletionOption.ResponseHeadersRead))
		Check(noOrigin.StatusCode == HttpStatusCode.Forbidden, "Hotkey events allowed a request without a frontend origin.");
	using var request = new HttpRequestMessage(HttpMethod.Get, "/api/hotkey-events");
	request.Headers.Add("Origin", "http://127.0.0.1:24002");
	using HttpResponseMessage events = await hotkeyClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
	events.EnsureSuccessStatusCode();
	using var reader = new StreamReader(await events.Content.ReadAsStreamAsync());
	Check(await reader.ReadLineAsync() == ": connected" && await reader.ReadLineAsync() == "", "Hotkey event stream did not start.");
	using (var duplicate = new HttpRequestMessage(HttpMethod.Get, "/api/hotkey-events"))
	{
		duplicate.Headers.Add("Origin", "http://127.0.0.1:24002");
		using HttpResponseMessage conflict = await hotkeyClient.SendAsync(duplicate, HttpCompletionOption.ResponseHeadersRead);
		Check(conflict.StatusCode == HttpStatusCode.Conflict, "Multiple hotkey tabs were accepted.");
	}
	signal.Publish(true);
	Check(await reader.ReadLineAsync() == "data: down" && await reader.ReadLineAsync() == "", "Hotkey press was not delivered.");
	signal.Publish(false);
	Check(await reader.ReadLineAsync() == "data: up" && await reader.ReadLineAsync() == "", "Hotkey release was not delivered.");
	signal.SetAvailable(false);
	Check(await reader.ReadLineAsync() == null, "Hotkey stream stayed open after the shortcut was disabled.");
}

using (var configuredServer = new AssistantServer(frontendPort: 24001))
	Check(configuredServer.Address == "http://127.0.0.1:24001/", "Configured frontend address was not applied.");
{
	string normalized = AssistantServer.NormalizeProcessOutput("\u001b[32m✔ Ready in 1.2s → http://127.0.0.1\u001b[0m");
	Check(normalized == "✔ Ready in 1.2s → http://127.0.0.1",
		"Frontend console output retained terminal escapes or corrupted Unicode symbols.");
}
if (OperatingSystem.IsWindows())
{
	using var job = new AssistantProcessJob();
	var start = new ProcessStartInfo("node") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
	start.ArgumentList.Add("-e");
	start.ArgumentList.Add("const {spawn}=require('node:child_process'); const child=spawn(process.execPath,['-e','setInterval(()=>{},1000)'],{stdio:'ignore'}); console.log(child.pid); setInterval(()=>{},1000)");
	using var parent = Process.Start(start);
	job.Add(parent);
	string childId = await parent.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(10));
	using var child = Process.GetProcessById(int.Parse(childId));
	job.Dispose();
	await parent.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
	await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
	Check(parent.HasExited && child.HasExited, "Closing the assistant job left a frontend child running.");
}
using (var configuredApi = new AssistantApi(Path.GetTempPath(), new OllamaClient(new FakeOllama()), 0, 24001))
{
	await configuredApi.StartAsync(CancellationToken.None);
	using var configuredClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(configuredApi.Address) };
	using var allowed = new HttpRequestMessage(HttpMethod.Get, "/api/health");
	allowed.Headers.Add("Origin", "http://127.0.0.1:24001");
	using HttpResponseMessage allowedResponse = await configuredClient.SendAsync(allowed);
	Check(allowedResponse.IsSuccessStatusCode, "The configured frontend origin was rejected.");
	using var rejected = new HttpRequestMessage(HttpMethod.Get, "/api/health");
	rejected.Headers.Add("Origin", "http://127.0.0.1:21377");
	using HttpResponseMessage rejectedResponse = await configuredClient.SendAsync(rejected);
	Check(rejectedResponse.StatusCode == HttpStatusCode.Forbidden, "The old frontend origin was still accepted.");
}

using (HttpResponseMessage response = await client.GetAsync("/api/health"))
{
	response.EnsureSuccessStatusCode();
	using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
	Check(body.RootElement.GetProperty("service").GetString() == "spawacz-assistant", "Backend health identity is incorrect.");
}
using (HttpResponseMessage response = await client.GetAsync("/api/recognition-models"))
{
	response.EnsureSuccessStatusCode();
	using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
	JsonElement models = body.RootElement.GetProperty("models");
	Check(models.GetArrayLength() == 2 && models[0].GetProperty("id").GetString() == "base"
		&& models[1].GetProperty("id").GetString() == "small"
		&& !models[0].GetProperty("available").GetBoolean() && !models[1].GetProperty("available").GetBoolean(),
		"Missing recognition models were not reported correctly.");
}
{
	string root = Path.Combine(Path.GetTempPath(), "spawacz-model-test-" + Guid.NewGuid().ToString("N"));
	string module = Path.Combine(root, "Modules", "AiAssistant");
	string frontend = Path.Combine(module, "Frontend");
	string whisper = Path.Combine(module, "Runtime", "whisper");
	Directory.CreateDirectory(frontend);
	Directory.CreateDirectory(whisper);
	string marker = Path.Combine(frontend, "package.json");
	string model = Path.Combine(whisper, "ggml-small.bin");
	try
	{
		File.WriteAllText(marker, "{}");
		File.WriteAllBytes(model, new byte[] { 1 });
		var recognition = new SpeechRecognition(root);
		Check(!recognition.IsModelAvailable("base") && recognition.IsModelAvailable("small"),
			"Available models were not detected independently.");
	}
	finally
	{
		File.Delete(model);
		File.Delete(marker);
		Directory.Delete(whisper);
		Directory.Delete(Path.Combine(module, "Runtime"));
		Directory.Delete(frontend);
		Directory.Delete(module);
		Directory.Delete(Path.Combine(root, "Modules"));
		Directory.Delete(root);
	}
}
using (var probeHandler = new FakeStatusResponses())
using (var monitor = new AssistantStatusMonitor(probeHandler, frontendPort: 24001))
{
	Check(await monitor.FrontendAsync(CancellationToken.None), "A responsive frontend was reported offline.");
	Check(probeHandler.LastPort == 24001, "Frontend status checked the wrong port.");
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
{
	string root = Path.Combine(Path.GetTempPath(), "spawacz-story-tests-" + Guid.NewGuid().ToString("N"));
	string characters = Path.Combine(root, "story-packs", "lost", "02-characters");
	string locations = Path.Combine(root, "story-packs", "lost", "03-locations");
	string scenarios = Path.Combine(root, "story-packs", "lost", "scenarios");
	string perspectives = Path.Combine(root, "story-packs", "lost", "perspectives");
	Directory.CreateDirectory(characters);
	Directory.CreateDirectory(locations);
	Directory.CreateDirectory(scenarios);
	Directory.CreateDirectory(perspectives);
	File.WriteAllText(Path.Combine(root, "story-packs", "lost", "pack.json"),
		"{\"id\":\"lost\",\"name\":\"Lost\",\"checkpoints\":[{\"id\":\"s02e01\",\"label\":\"Start of S02E01\"},"
		+ "{\"id\":\"s02e02\",\"label\":\"Start of S02E02\"},{\"id\":\"s02e03\",\"label\":\"Start of S02E03\"}],"
		+ "\"characters\":[{\"id\":\"jack\",\"name\":\"Jack Shephard\"},{\"id\":\"kate\",\"name\":\"Kate Austen\"},"
		+ "{\"id\":\"sayid\",\"name\":\"Sayid Jarrah\"}],\"defaultSituation\":\"Talk\"}");
	File.WriteAllText(Path.Combine(perspectives, "kate.md"),
		"---\nperspective: kate\n---\n# Kate\n## General info\nKATE_PRIVATE\n"
		+ "## After s02e01 - Past\nKATE_EARLIER\n## After s02e03 - Future\nKATE_FUTURE\n");
	File.WriteAllText(Path.Combine(perspectives, "sayid.md"),
		"---\nperspective: sayid\n---\n# Sayid\n## General info\nSAYID_PRIVATE\n");
	foreach (var scenario in StoryKnowledge.Scenarios)
		File.WriteAllText(Path.Combine(scenarios, scenario.Key.ToUpperInvariant() + " - " + scenario.Value + ".md"), "# " + scenario.Value + "\nThe selected scene begins.");
	File.WriteAllText(Path.Combine(characters, "jack-hatch-scene.md"),
		"---\nperspective: jack\n---\n# Jack\n## General info\nJack is practical.\n"
		+ "## S01E20 - Optional biography\n" + new string('x', 3100) + "\n"
		+ "## S01E25\nJack sees the open shaft.\n"
		+ "## S02E01\nJack recognizes Desmond at the computer.\n"
		+ "## S02E03\nJack learns the protocol.\n");
	File.WriteAllText(Path.Combine(characters, "desmond-hume.md"),
		"---\nperspective: jack\nknown_after: S02E01\n---\n# Desmond\n## General info\nDESMOND_BASELINE\n"
		+ "## Private S01E01 - Desmond\nPRIVATE_DESMOND_SECRET\n");
	File.WriteAllText(Path.Combine(characters, "private-character.md"),
		"---\nperspective: character\n---\n# Desmond\n## General info\nCHARACTER_ONLY_SECRET\n"
		+ "## S01E01 - Desmond\nCHARACTER_ONLY_EVENT\n");
	File.WriteAllText(Path.Combine(locations, "the-swan.md"),
		"---\nperspective: jack\n---\n# The Hatch\n## General info\nJack's observations only.\n"
		+ "## S01E25\nThe shaft is open.\n## S02E01\nA computer is here.\n"
		+ "## S02E03\nThe timer resets to 108 minutes.\n## S02E04\nHIDDEN_REVELATION\n"
		+ "## Stage 2 - Undated legacy knowledge\nUNDATED_SPOILER\n");
	using var storyHandler = new FakeOllama();
	using var storyApi = new AssistantApi(root, new OllamaClient(storyHandler), 0);
	await storyApi.StartAsync(CancellationToken.None);
	using var storyClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(storyApi.Address) };
	try
	{
		using (HttpResponseMessage settings = await storyClient.GetAsync("/api/chat-settings"))
		{
			using JsonDocument body = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
			Check(body.RootElement.GetProperty("storyScenarios").GetProperty("s02e03").GetString() == "Orientation",
				"Named episode scenarios were not exposed to the frontend.");
		}
		using (HttpResponseMessage settings = await storyClient.GetAsync("/api/story-packs"))
		{
			using JsonDocument body = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
			Check(body.RootElement.GetProperty("packs")[0].GetProperty("id").GetString() == "lost",
				"Story packs were not exposed to the frontend.");
			Check(body.RootElement.GetProperty("packs")[0].GetProperty("characters")[1].GetProperty("name").GetString() == "Kate Austen",
				"Story character names were not exposed to the frontend.");
		}
		foreach (string speaker in new[] { "kate", "sayid" })
		{
			using HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat",
				new { prompt = "What about turtles?", storyMode = "story", storyPack = "lost", storyCheckpoint = "s02e03",
					storyPlayer = "jack", storySpeaker = speaker, storySituation = "A debate about turtles." });
			response.EnsureSuccessStatusCode();
			string context = storyHandler.LastRequest.GetProperty("messages")[0].GetProperty("content").GetString();
			Check(context.Contains("Jack Shephard") && context.Contains("A debate about turtles.")
				&& !context.Contains("selected scene begins") && !context.Contains("Jack is practical.")
				&& context.Contains("KATE_PRIVATE") == (speaker == "kate")
				&& context.Contains("KATE_EARLIER") == (speaker == "kate")
				&& !context.Contains("KATE_FUTURE")
				&& context.Contains("SAYID_PRIVATE") == (speaker == "sayid"),
				"Custom situation or per-character episode filtering failed: " + speaker);
		}
		foreach (object invalidStory in new object[]
		{
			new { prompt = "Hello", storyMode = "story", storyPack = "lost", storyCheckpoint = "s02e03", storyPlayer = "jack", storySpeaker = "jack", storySituation = "Talk" },
			new { prompt = "Hello", storyMode = "story", storyPack = "lost", storyCheckpoint = "s02e03", storyPlayer = "jack", storySpeaker = "unknown", storySituation = "Talk" },
			new { prompt = "Hello", storyMode = "story", storyPack = "lost", storyCheckpoint = "s02e03", storyPlayer = "jack", storySpeaker = "kate", storySituation = " " },
			new { prompt = "Hello", storyMode = "story", storyPack = "lost", storyCheckpoint = "s02e03", storyPlayer = "jack", storySpeaker = "kate", storySituation = new string('x', 1001) },
			new { prompt = "Hello", storyPlayer = "jack", storySpeaker = "kate", storySituation = "Talk" }
		})
		{
			using HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat", invalidStory);
			Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "Invalid character story was accepted.");
		}
		File.WriteAllText(Path.Combine(perspectives, "kate.md"),
			"---\nperspective: kate\n---\n## General info\nKate.\n## After missing-checkpoint\nUNKNOWN_EVENT\n");
		using (HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat",
			new { prompt = "Hello", storyMode = "story", storyPack = "lost", storyCheckpoint = "s02e03",
				storyPlayer = "jack", storySpeaker = "kate", storySituation = "Talk" }))
			Check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "An unknown note checkpoint was silently accepted.");
		foreach (string episode in StoryKnowledge.Scenarios.Keys)
		{
			using HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat",
				new { prompt = "Desmond, computer, protocol, timer?", storyMode = "lost-hatch", storyEpisode = episode });
			response.EnsureSuccessStatusCode();
			string context = storyHandler.LastRequest.GetProperty("messages")[0].GetProperty("content").GetString();
			Check(context.Contains("Jack is practical.") && context.Contains("START of " + episode.ToUpperInvariant())
				&& !context.Contains("HIDDEN_REVELATION") && !context.Contains("UNDATED_SPOILER")
				&& !context.Contains("PRIVATE_DESMOND_SECRET") && !context.Contains("CHARACTER_ONLY_SECRET")
				&& !context.Contains("CHARACTER_ONLY_EVENT"),
				"Story baseline, scenario or cutoff filtering failed.");
			bool afterEntry = episode != "s02e01";
			bool afterOrientation = episode == "s02e04";
			Check(context.Contains("A computer is here.") == afterEntry
				&& context.Contains("Jack recognizes Desmond") == afterEntry
				&& context.Contains("DESMOND_BASELINE") == afterEntry
				&& context.Contains("Jack learns the protocol") == afterOrientation
				&& context.Contains("108 minutes") == afterOrientation,
				"The selected episode was not an exclusive, start-of-episode cutoff: " + episode);
		}
		using (HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat", new { prompt = "Hello", storyMode = "invalid" }))
			Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "An unknown story mode was accepted.");
		foreach (object invalid in new object[]
		{
			new { prompt = "Hello", storyMode = "lost-hatch" },
			new { prompt = "Hello", storyMode = "lost-hatch", storyEpisode = "s02e99" },
			new { prompt = "Hello", storyEpisode = "s02e01" }
		})
		{
			using HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat", invalid);
			Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "An invalid or missing story cutoff was accepted.");
		}
		using (HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat", new { prompt = new string('x', 1600), contextTokens = 8192, storyMode = "lost-hatch", storyEpisode = "s02e03" }))
			Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "Story context reserve was not enforced.");
		File.WriteAllText(Path.Combine(scenarios, "S02E03 - Orientation.md"), "");
		using (HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat", new { prompt = "Hello", storyMode = "lost-hatch", storyEpisode = "s02e03" }))
			Check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "An empty scenario was not reported.");
		File.Delete(Path.Combine(scenarios, "S02E03 - Orientation.md"));
		using (HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat", new { prompt = "Hello", storyMode = "lost-hatch", storyEpisode = "s02e03" }))
			Check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "A missing scenario file was silently ignored.");
		File.Delete(Path.Combine(locations, "the-swan.md"));
		using (HttpResponseMessage response = await storyClient.PostAsJsonAsync("/api/chat", new { prompt = "Hello", storyMode = "lost-hatch", storyEpisode = "s02e01" }))
			Check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "A missing story note was silently ignored.");
		string largePack = Path.Combine(root, "story-packs", "large");
		Directory.CreateDirectory(largePack);
		File.WriteAllText(Path.Combine(largePack, "pack.json"), JsonSerializer.Serialize(new
		{
			id = "large", name = "Large cast",
			checkpoints = new[] { new { id = "start", label = "Start" } },
			characters = Enumerable.Range(1, 201).Select(index => new { id = "character" + index, name = "Character " + index }),
			defaultSituation = "Talk."
		}));
		Check(new StoryKnowledge(root).GetPacks().Single(pack => pack.Id == "large").Characters.Count == 201,
			"A story pack with more than 200 characters was rejected.");
	}
	finally { Directory.Delete(root, true); }
}
if (Environment.GetEnvironmentVariable("TEST_LOST_STORY_PACK") is string storyRoot && !string.IsNullOrWhiteSpace(storyRoot))
{
	var knowledge = new StoryKnowledge(storyRoot);
	var lost = knowledge.GetPacks().Single(pack => pack.Id == "lost");
	foreach (var character in lost.Characters)
	{
		string speaker = character.Id;
		string player = speaker == "jack" ? "locke" : "jack";
		foreach (var checkpoint in lost.Checkpoints)
		{
			string context = knowledge.BuildCharacterContext("lost", checkpoint.Id, player, speaker, new string('x', 1000));
			Check(context.Contains(character.Name) && Encoding.UTF8.GetByteCount(context) <= StoryKnowledge.ContextReserve,
				"Character perspective exceeded the story budget: " + speaker + " at " + checkpoint.Id);
		}
	}
	string jackBefore = knowledge.BuildCharacterContext("lost", "s02e24", "locke", "jack", "Talk.");
	string jackAfter = knowledge.BuildCharacterContext("lost", "s03e01", "locke", "jack", "Talk.");
	Check(!jackBefore.Contains("Michael betrayed") && jackAfter.Contains("Michael betrayed")
		&& !jackAfter.Contains("radio tower"), "Jack's season-two finale was not gated to its completion.");
	string lockeBefore = knowledge.BuildCharacterContext("lost", "s05e07", "jack", "locke", "Talk.");
	string lockeAfter = knowledge.BuildCharacterContext("lost", "s05e08", "jack", "locke", "Talk.");
	Check(!lockeBefore.Contains("Ben visits him and kills him") && lockeAfter.Contains("Ben visits him and kills him")
		&& !lockeAfter.Contains("Penny anchors him"), "Locke's death cutoff or perspective isolation failed.");
	string desmondBefore = knowledge.BuildCharacterContext("lost", "s06e11", "jack", "desmond", "Talk.");
	string desmondAfter = knowledge.BuildCharacterContext("lost", "s06e12", "jack", "desmond", "Talk.");
	Check(!desmondBefore.Contains("powerful electromagnetic field") && desmondAfter.Contains("powerful")
		&& !desmondAfter.Contains("pushes Desmond into a well"), "Desmond's season-six cutoff failed.");
	string kateEarly = knowledge.BuildCharacterContext("lost", "s02e01", "jack", "kate", "A discussion about turtles.");
	string kateLater = knowledge.BuildCharacterContext("lost", "s02e03", "jack", "kate", "A discussion about turtles.");
	string kateAfter = knowledge.BuildCharacterContext("lost", "s02e04", "jack", "kate", "A discussion about turtles.");
	Check(!kateEarly.Contains("Desmond") && kateLater.Contains("Desmond") && !kateLater.Contains("damages the computer")
		&& kateAfter.Contains("damages the computer")
		&& !kateLater.Contains("## After s02e03") && !kateLater.Contains("former Iraqi"),
		"Kate's actual perspective or episode cutoff is incorrect.");
	string exampleEarly = knowledge.BuildCharacterContext("example", "before-party", "alex", "sam", "Discuss the party.");
	string exampleLate = knowledge.BuildCharacterContext("example", "after-party", "alex", "sam", "Discuss the party.");
	Check(!exampleEarly.Contains("moved the cake") && exampleLate.Contains("moved the cake")
		&& !exampleLate.Contains("Alex saw the cake"), "Custom pack checkpoint or perspective filtering failed.");
	string early = knowledge.BuildContext("Desmond, Swan, Kelvin, alarm, protocol", "s02e01");
	Check(!early.Contains("Desmond") && !early.Contains("108 minutes") && !early.Contains("Marvin Candle")
		&& !early.Contains("Kelvin"),
		"The start-of-S02E01 scene leaked information from inside the hatch.");
	string recognized = knowledge.BuildContext("Desmond, Kelvin and the protocol", "s02e02");
	Check(recognized.Contains("recognized the gunman as Desmond") && !recognized.Contains("108 minutes")
		&& !recognized.Contains("three years earlier"), "Jack's recognition and the protocol did not unlock separately.");
	foreach (var example in new[]
	{
		(Question: "Hello, Jack.", Expected: "Desmond fled"),
		(Question: "Why is the clock beeping?", Expected: "four minutes"),
		(Question: "Co to za pikanie?", Expected: "four minutes"),
		(Question: "Desmond mentioned Kelvin and his boat.", Expected: "three years"),
		(Question: "Do you remember Sarah at the stadium?", Expected: "regained movement"),
		(Question: "What happened to Boone?", Expected: "save Boone"),
		(Question: "What do you know about Vincent?", Expected: "yellow Labrador")
	})
	{
		string retrieved = knowledge.BuildContext(example.Question, "s02e04");
		string normalized = System.Text.RegularExpressions.Regex.Replace(retrieved, @"\s+", " ");
		Check(normalized.Contains(example.Expected) && retrieved.Contains("108 minutes")
			&& retrieved.Contains("4 8 15 16 23 42") && retrieved.Contains("START of S02E04")
			&& !retrieved.Contains("Stage 3") && !retrieved.Contains("Later revelations")
			&& Encoding.UTF8.GetByteCount(retrieved) <= StoryKnowledge.ContextReserve,
			"The scene lost essential knowledge or relevant character details for: " + example.Question + "\n" + retrieved);
	}
	if (Environment.GetEnvironmentVariable("TEST_LOST_STORY_OLLAMA") == "1")
	{
		using var liveApi = new AssistantApi(storyRoot, port: 0);
		await liveApi.StartAsync(CancellationToken.None);
		using var liveClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(liveApi.Address), Timeout = TimeSpan.FromMinutes(5) };
		using HttpResponseMessage response = await liveClient.PostAsJsonAsync("/api/chat", new { prompt = "Jack, who is Desmond, how do you know him, and why is that clock beeping?", storyMode = "lost-hatch", storyEpisode = "s02e04", model = "qwen3.5:4b" });
		response.EnsureSuccessStatusCode();
		using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
		Check(!string.IsNullOrWhiteSpace(body.RootElement.GetProperty("answer").GetString()), "The live story model returned an empty answer.");
		Console.WriteLine("Live Lost story answer: " + body.RootElement.GetProperty("answer").GetString());
		Console.WriteLine("Live Lost story request succeeded.");
	}
}
{
	string logDirectory = Path.Combine(Path.GetTempPath(), "spawacz-chat-tests-" + Guid.NewGuid().ToString("N"));
	var diagnostics = new AssistantDiagnostics(true, logDirectory);
	using var chatHandler = new FakeOllama();
	using var chatApi = new AssistantApi(Path.GetTempPath(), new OllamaClient(chatHandler), 0,
		chatOptions: new AssistantChatOptions { SystemPrompt = "Be concise.", Preset = "Pirate" }, diagnostics: diagnostics);
	await chatApi.StartAsync(CancellationToken.None);
	using var chatClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(chatApi.Address) };
	try
	{
		using (HttpResponseMessage settings = await chatClient.GetAsync("/api/chat-settings"))
		{
			using JsonDocument data = JsonDocument.Parse(await settings.Content.ReadAsStringAsync());
			Check(data.RootElement.GetProperty("preset").GetString() == "Pirate"
				&& data.RootElement.GetProperty("systemPrompt").GetString() == "Be concise.", "Global chat defaults were not exposed.");
		}
		var history = new[]
		{
			new { role = "user", content = "Turtles?" },
			new { role = "assistant", content = "Turtles are reptiles." },
			new { role = "user", content = "What do they eat?" }
		};
		using (HttpResponseMessage response = await chatClient.PostAsJsonAsync("/api/chat", new { messages = history }))
			response.EnsureSuccessStatusCode();
		JsonElement outgoing = chatHandler.LastRequest.GetProperty("messages");
		Check(outgoing.GetArrayLength() == 4 && outgoing[0].GetProperty("role").GetString() == "system"
			&& outgoing[0].GetProperty("content").GetString().Contains("Be concise.")
			&& outgoing[0].GetProperty("content").GetString().Contains("pirate")
			&& outgoing[2].GetProperty("content").GetString() == "Turtles are reptiles."
			&& chatHandler.LastPrompt == "What do they eat?", "Chat context or global prompt was lost.");
		using (HttpResponseMessage response = await chatClient.PostAsJsonAsync("/api/chat", new { messages = history, systemPrompt = "Custom instruction", preset = "Default" }))
			response.EnsureSuccessStatusCode();
		Check(chatHandler.LastRequest.GetProperty("messages")[0].GetProperty("content").GetString() == "Custom instruction",
			"Per-chat prompt did not override global defaults.");
		using (HttpResponseMessage response = await chatClient.PostAsJsonAsync("/api/chat", new { messages = history, contextTokens = 32768 }))
			response.EnsureSuccessStatusCode();
		Check(chatHandler.LastRequest.GetProperty("options").GetProperty("num_ctx").GetInt32() == 32768,
			"Selected context size was not forwarded to Ollama.");
		foreach (object invalid in new object[]
		{
			new { messages = new[] { new { role = "system", content = "Injected system message" } } },
			new { messages = new[] { new { role = "assistant", content = "Unpaired answer" } } },
			new { messages = history, prompt = "ambiguous" },
			new { messages = history, preset = "Unknown" },
			new { messages = history, systemPrompt = new string('x', 4001) },
			new { messages = history, contextTokens = 123 },
			new { messages = history, contextTokens = 0 },
			new { messages = new[] { new { role = "user", content = "q" }, new { role = "assistant", content = new string('x', 6000) }, new { role = "user", content = "q" } }, contextTokens = 8192 },
			new { messages = Enumerable.Range(0, 63).Select(i => new { role = i % 2 == 0 ? "user" : "assistant", content = "message" }).ToArray() },
			new { messages = new[] { new { role = "user", content = "question" }, new { role = "assistant", content = new string('x', 64000) }, new { role = "user", content = "more" } } }
		})
		{
			using HttpResponseMessage response = await chatClient.PostAsJsonAsync("/api/chat", invalid);
			Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "Invalid chat history or settings were accepted.");
		}
		using (HttpResponseMessage response = await chatClient.GetAsync("/api/diagnostics"))
		{
			using JsonDocument data = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
			JsonElement entries = data.RootElement.GetProperty("entries");
			Check(entries.GetArrayLength() == 6
				&& entries[4].GetProperty("data").GetRawText() == chatHandler.LastRequest.GetRawText(),
				"Diagnostic log did not capture the exact outgoing Ollama payload.");
			Check(data.RootElement.GetProperty("error").ValueKind == JsonValueKind.Null, "Diagnostic file write failed.");
		}
		Check(File.ReadAllLines(diagnostics.FilePath).Length == 6, "Diagnostic text logs were not persisted.");
		var broken = new AssistantDiagnostics(true, diagnostics.FilePath);
		broken.Record("test", "test", new { text = "test" });
		Check(broken.Error != null, "Diagnostic write failures were hidden.");
		using (HttpResponseMessage response = await chatClient.PostAsync("/api/diagnostics/clear", null))
			response.EnsureSuccessStatusCode();
		Check(!File.Exists(diagnostics.FilePath), "Clear logs left the diagnostic file behind.");
		var disabled = new AssistantDiagnostics(false, logDirectory);
		disabled.Record("test", "test", new { text = "private" });
		Check(!File.Exists(disabled.FilePath), "Disabled logging saved conversation content.");
	}
	finally
	{
		File.Delete(diagnostics.FilePath);
		File.Delete(diagnostics.FilePath + ".previous");
		if (Directory.Exists(logDirectory)) Directory.Delete(logDirectory);
	}
}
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
using (var badModel = new ByteArrayContent(CreateWav(new short[] { 0 }, 16000)))
{
	badModel.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
	using HttpResponseMessage response = await client.PostAsync("/api/transcribe?language=pl&model=..%2Fbase", badModel);
	Check(response.StatusCode == HttpStatusCode.UnprocessableEntity, "Unsupported recognition model was accepted.");
}
using (var missingModel = new ByteArrayContent(CreateWav(new short[] { 0 }, 16000)))
{
	missingModel.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
	using HttpResponseMessage response = await client.PostAsync("/api/transcribe?language=pl&model=small", missingModel);
	Check(response.StatusCode == HttpStatusCode.ServiceUnavailable
		&& (await response.Content.ReadAsStringAsync()).Contains("selected Whisper small model is missing"),
		"Missing selected model should be reported without silently falling back.");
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
using (var cancel = new CancellationTokenSource())
{
	Task<HttpResponseMessage> cancelled = client.PostAsJsonAsync("/api/chat", new { prompt = "cancel me" }, cancel.Token);
	await handler.ChatStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
	cancel.Cancel();
	try
	{
		using HttpResponseMessage response = await cancelled;
		throw new InvalidOperationException("The chat request was not cancelled.");
	}
	catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
	await handler.ChatCancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
	handler.BlockChat = false;
	using HttpResponseMessage health = await client.GetAsync("/api/health");
	health.EnsureSuccessStatusCode();
	for (int attempt = 0; ; attempt++)
	{
		using HttpResponseMessage response = await client.PostAsJsonAsync("/api/chat", new { prompt = "after cancellation" });
		if (response.StatusCode != HttpStatusCode.Conflict || attempt == 20)
		{
			response.EnsureSuccessStatusCode();
			break;
		}
		await Task.Delay(50);
	}
}

handler.ResetChatBlock();
Task<HttpResponseMessage> interrupted = client.PostAsJsonAsync("/api/chat", new { prompt = "wait again" });
await handler.ChatStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
await api.StopAsync().WaitAsync(TimeSpan.FromSeconds(10));
try { using HttpResponseMessage response = await interrupted; }
catch (HttpRequestException) { }
catch (TaskCanceledException) { }

Console.WriteLine("Assistant API tests passed.");

if (Environment.GetEnvironmentVariable("TEST_FRONTEND_LIFECYCLE") == "1")
{
	using var probe = new HttpClient(new HttpClientHandler { UseProxy = false });
	for (int attempt = 0; attempt < 2; attempt++)
	{
		using var server = new AssistantServer(Directory.GetCurrentDirectory(), frontendPort: 24012);
		await server.StartAsync();
		await server.StartAsync();
		Check(server.IsFrontendReady && server.IsBackendRunning, "Reopening the assistant did not preserve both services.");
		using HttpResponseMessage frontend = await probe.GetAsync(server.Address);
		frontend.EnsureSuccessStatusCode();
		using HttpResponseMessage backend = await probe.GetAsync("http://127.0.0.1:21378/api/health");
		backend.EnsureSuccessStatusCode();
		await server.StopAsync();
		Check(!server.IsFrontendReady && !server.IsBackendRunning, "Stop left an assistant service running.");
		await server.StopAsync();
		await server.StartAsync();
		Check(server.IsFrontendReady && server.IsBackendRunning, "The stopped assistant could not restart.");
		using HttpResponseMessage restarted = await probe.GetAsync(server.Address);
		restarted.EnsureSuccessStatusCode();
	}
	Console.WriteLine("Frontend start, reopen, cleanup and restart passed.");
}

if (Environment.GetEnvironmentVariable("TEST_LOCAL_SPEECH") == "1")
{
	string root = Directory.GetCurrentDirectory();
	var piper = new PiperSpeech(root);
	byte[] generated = await piper.SynthesizeAsync("asystencie powiedz coś o żółwiach", "pl", CancellationToken.None);
	byte[] recording = ResamplePiperWav(generated);
	string directory = Path.Combine(Path.GetTempPath(), "spawacz-voice-log-tests-" + Guid.NewGuid().ToString("N"));
	var diagnostics = new AssistantDiagnostics(true, directory);
	try
	{
		using var localApi = new AssistantApi(root, new OllamaClient(new FakeOllama()), 0, diagnostics: diagnostics);
		await localApi.StartAsync(CancellationToken.None);
		using var localClient = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(localApi.Address), Timeout = TimeSpan.FromMinutes(5) };
		using var content = new ByteArrayContent(recording);
		content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
		using HttpResponseMessage response = await localClient.PostAsync("/api/transcribe?language=pl", content);
		string json = await response.Content.ReadAsStringAsync();
		if (!response.IsSuccessStatusCode) throw new InvalidOperationException("Recognition failed: " + json);
		using JsonDocument body = JsonDocument.Parse(json);
		string text = body.RootElement.GetProperty("text").GetString();
		JsonElement runtime = body.RootElement.GetProperty("runtime");
		Console.WriteLine("Recognition runtime: " + runtime.GetRawText());
		Check(runtime.GetProperty("loaded").ValueKind == JsonValueKind.String, "Recognition did not report its loaded runtime.");
		if (Environment.GetEnvironmentVariable("TEST_WHISPER_CUDA") != "1")
			Check(runtime.GetProperty("loaded").GetString() == "CpuNoAvx", "CPU selection did not use the CPU runtime.");
		if (Environment.GetEnvironmentVariable("TEST_REQUIRE_CUDA") == "1")
			Check(runtime.GetProperty("loaded").GetString() == "Cuda12" && !runtime.GetProperty("cpuFallback").GetBoolean(),
				"CUDA validation required the GPU runtime but CPU fallback occurred.");
		Console.WriteLine("Piper/Whisper transcription: " + text);
		Check(text.StartsWith("asystencie", StringComparison.OrdinalIgnoreCase)
			&& text.Contains("powiedz", StringComparison.OrdinalIgnoreCase)
			&& text.Contains("coś", StringComparison.OrdinalIgnoreCase)
			&& text.Contains("żółw", StringComparison.OrdinalIgnoreCase), "Polish speech was not recognized correctly.");
		using HttpResponseMessage logs = await localClient.GetAsync("/api/diagnostics");
		using JsonDocument entries = JsonDocument.Parse(await logs.Content.ReadAsStringAsync());
		Check(entries.RootElement.GetProperty("entries")[1].GetProperty("data").GetProperty("text").GetString() == text,
			"Recognition log did not preserve the exact Whisper transcript.");
		Check(File.ReadAllLines(diagnostics.FilePath).Length == 2, "Recognition diagnostics were not persisted.");
		{
			var recognition = new SpeechRecognition(root);
			// A long recording keeps native inference active when cancellation arrives.
			short[] samples = Enumerable.Range(0, 25 * 16000)
				.Select(i => BitConverter.ToInt16(recording, 44 + i % ((recording.Length - 44) / 2) * 2)).ToArray();
			using var cancel = new CancellationTokenSource();
			try
			{
				Task<string> transcription = recognition.TranscribeAsync(CreateWav(samples, 16000), "pl", "base", cancel.Token);
				cancel.CancelAfter(TimeSpan.FromMilliseconds(50));
				await transcription;
				throw new InvalidOperationException("Whisper completed before the cancellation regression could run.");
			}
			catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
			string afterCancel = await recognition.TranscribeAsync(recording, "pl", "base", CancellationToken.None);
			Check(afterCancel.Contains("żółw", StringComparison.OrdinalIgnoreCase), "Whisper could not transcribe after cancellation.");
			using HttpResponseMessage health = await localClient.GetAsync("/api/health");
			health.EnsureSuccessStatusCode();
			Console.WriteLine("Whisper cancellation and subsequent transcription passed.");
		}
		if (Environment.GetEnvironmentVariable("TEST_WHISPER_SMALL") == "1")
		{
			using var smallAudio = new ByteArrayContent(recording);
			smallAudio.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("audio/wav");
			using HttpResponseMessage smallResponse = await localClient.PostAsync("/api/transcribe?language=pl&model=small", smallAudio);
			string smallJson = await smallResponse.Content.ReadAsStringAsync();
			if (!smallResponse.IsSuccessStatusCode) throw new InvalidOperationException("Small-model recognition failed: " + smallJson);
			using JsonDocument smallBody = JsonDocument.Parse(smallJson);
			string smallText = smallBody.RootElement.GetProperty("text").GetString();
			Console.WriteLine("Whisper small transcription: " + smallText);
			Check(smallText.Contains("asystencie", StringComparison.OrdinalIgnoreCase)
				&& smallText.Contains("powiedz", StringComparison.OrdinalIgnoreCase)
				&& smallText.Contains("żółw", StringComparison.OrdinalIgnoreCase), "Small model did not recognize the Polish speech.");
			using HttpResponseMessage smallLogs = await localClient.GetAsync("/api/diagnostics");
			using JsonDocument smallEntries = JsonDocument.Parse(await smallLogs.Content.ReadAsStringAsync());
			Check(smallEntries.RootElement.GetProperty("entries")[2].GetProperty("data").GetProperty("model").GetString() == "ggml-small.bin"
				&& smallEntries.RootElement.GetProperty("entries")[3].GetProperty("data").GetProperty("text").GetString() == smallText,
				"Diagnostics did not capture the selected small model and its transcript.");
			const string sample = "Dlaczego żółwie mieszkają w wodzie i jak długo żyją?";
			byte[] secondRecording = ResamplePiperWav(await piper.SynthesizeAsync(sample, "pl", CancellationToken.None));
			var recognition = new SpeechRecognition(root);
			string baseText = await recognition.TranscribeAsync(secondRecording, "pl", "base", CancellationToken.None);
			string smallSecondText = await recognition.TranscribeAsync(secondRecording, "pl", "small", CancellationToken.None);
			Console.WriteLine("Expected: " + sample);
			Console.WriteLine("Whisper base: " + baseText);
			Console.WriteLine("Whisper small: " + smallSecondText);
		}
	}
	finally
	{
		diagnostics.Clear();
		if (Directory.Exists(directory)) Directory.Delete(directory);
	}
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

internal sealed class FailingOllama : HttpMessageHandler
{
	protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		=> throw new HttpRequestException("Ollama unavailable for test.");
}

internal sealed class FakeOllama : HttpMessageHandler
{
	public JsonElement LastRequest { get; private set; }
	public string LastPrompt { get; private set; }
	public string LastModel { get; private set; }
	public bool BlockChat { get; set; }
	public TaskCompletionSource<bool> ChatStarted { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
	public TaskCompletionSource<bool> ReleaseChat { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
	public TaskCompletionSource<bool> ChatCancelled { get; private set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

	public void ResetChatBlock()
	{
		ChatStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
		ReleaseChat = new(TaskCreationOptions.RunContinuationsAsynchronously);
		ChatCancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
		BlockChat = true;
	}

	protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		if (request.RequestUri.AbsolutePath == "/api/tags")
			return JsonResponse("{\"models\":[{\"name\":\"qwen3.5:4b\"},{\"name\":\"remote:cloud\"},{\"name\":\"proxy\",\"remote_host\":\"example.com\"},{\"name\":\"embed\",\"capabilities\":[\"embedding\"]}]}");
		if (request.RequestUri.AbsolutePath != "/api/chat") throw new InvalidOperationException("Unexpected Ollama endpoint.");
		using JsonDocument body = JsonDocument.Parse(await request.Content.ReadAsStringAsync(cancellationToken));
		LastRequest = body.RootElement.Clone();
		LastModel = body.RootElement.GetProperty("model").GetString();
		JsonElement messages = body.RootElement.GetProperty("messages");
		LastPrompt = messages[messages.GetArrayLength() - 1].GetProperty("content").GetString();
		CheckChatOptions(body.RootElement);
		if (BlockChat)
		{
			ChatStarted.TrySetResult(true);
			try { await ReleaseChat.Task.WaitAsync(cancellationToken); }
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				ChatCancelled.TrySetResult(true);
				throw;
			}
		}
		return JsonResponse("{\"message\":{\"content\":\"Turtles are reptiles.\"}}");
	}

	private static void CheckChatOptions(JsonElement body)
	{
		if (body.GetProperty("stream").GetBoolean() || body.GetProperty("think").GetBoolean()
			|| !new[] { 8192, 16384, 32768, 65536, 131072 }.Contains(body.GetProperty("options").GetProperty("num_ctx").GetInt32()))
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
	public int LastPort { get; private set; }

	protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
	{
		LastPort = request.RequestUri.Port;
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
