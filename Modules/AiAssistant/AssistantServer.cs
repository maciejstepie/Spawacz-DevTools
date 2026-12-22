using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Spawacz_DevTools
{
	internal sealed class AssistantServer : IDisposable
	{
		public string Address { get; }
		private readonly int _frontendPort;
		private readonly string _baseDirectory;
		private readonly AssistantApi _api;
		private readonly AssistantHotkeySignal _hotkeys = new AssistantHotkeySignal();
		private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();
		private readonly StringBuilder _output = new StringBuilder();
		private readonly AssistantLogBuffer _backendLogs = new AssistantLogBuffer();
		private readonly object _processLock = new object();
		private static readonly Regex TerminalEscapeSequence = new Regex(
			@"\x1B(?:\[[0-?]*[ -/]*[@-~]|\][^\x07]*(?:\x07|\x1B\\))", RegexOptions.Compiled);
		private Process _process;
		private AssistantProcessJob _processJob;
		private bool _processInJob;
		private volatile bool _ready;
		private volatile bool _stopping;

		public event Action UnexpectedExit;
		public bool IsFrontendReady => _ready;
		public bool IsBackendRunning => _api.IsRunning;

		public AssistantServer(string baseDirectory = null, int frontendPort = 21377, AssistantVoiceOptions voiceOptions = null,
			AssistantChatOptions chatOptions = null)
		{
			if (frontendPort < 1 || frontendPort > 65535 || frontendPort == 21378)
				throw new ArgumentOutOfRangeException(nameof(frontendPort));
			_frontendPort = frontendPort;
			Address = $"http://127.0.0.1:{frontendPort}/";
			_baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
			_api = new AssistantApi(_baseDirectory, frontendPort: frontendPort, voiceOptions: voiceOptions, hotkeys: _hotkeys, chatOptions: chatOptions, logs: _backendLogs);
		}

		public string FrontendLogs => Output();
		public string BackendLogs => _backendLogs.Snapshot();
		public void SetHotkeyAvailable(bool available) => _hotkeys.SetAvailable(available);
		public void PublishHotkey(bool pressed) => _hotkeys.Publish(pressed);

		public async Task StartAsync()
		{
			bool frontendReady;
			lock (_processLock)
			{
				frontendReady = _process != null && !_process.HasExited && _ready;
			}
			if (frontendReady)
			{
				await _api.StartAsync(_shutdown.Token);
				return;
			}
			StopProcess();
			_shutdown.Token.ThrowIfCancellationRequested();

			string frontend = FindFrontend();
			string cli = Path.Combine(frontend, "node_modules", "nuxt", "bin", "nuxt.mjs");
			if (!File.Exists(cli))
				throw new InvalidOperationException("Frontend dependencies are missing. Run pnpm install in " + frontend);

			_stopping = false;
			_ready = false;
			var readySignal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			var start = new ProcessStartInfo
			{
				FileName = "node",
				WorkingDirectory = frontend,
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				StandardOutputEncoding = new UTF8Encoding(false),
				StandardErrorEncoding = new UTF8Encoding(false),
			};
			start.ArgumentList.Add(cli);
			start.ArgumentList.Add("dev");
			start.ArgumentList.Add("--no-tui");
			start.ArgumentList.Add("--strictPort");
			start.ArgumentList.Add("--no-takeover");
			start.ArgumentList.Add("--host");
			start.ArgumentList.Add("127.0.0.1");
			start.ArgumentList.Add("--port");
			start.ArgumentList.Add(_frontendPort.ToString(System.Globalization.CultureInfo.InvariantCulture));
			start.Environment["NUXT_PUBLIC_API_BASE"] = "http://127.0.0.1:21378";
			var process = new Process { StartInfo = start, EnableRaisingEvents = true };
			DataReceivedEventHandler onOutput = (sender, e) =>
			{
				RecordOutput(e.Data);
				if (e.Data != null && e.Data.Contains("Ready in", StringComparison.OrdinalIgnoreCase)
					&& e.Data.Contains(Address, StringComparison.OrdinalIgnoreCase))
					readySignal.TrySetResult(true);
			};
			process.OutputDataReceived += onOutput;
			process.ErrorDataReceived += onOutput;
			process.Exited += (sender, e) =>
			{
				if (_ready && !_stopping)
				{
					_ready = false;
					UnexpectedExit?.Invoke();
				}
			};

			try
			{
				await _api.StartAsync(_shutdown.Token);
				_backendLogs.Append($"{DateTimeOffset.Now:O} Backend started.");
				lock (_processLock)
				{
					_shutdown.Token.ThrowIfCancellationRequested();
					_processJob = new AssistantProcessJob();
					if (!process.Start())
						throw new InvalidOperationException("Could not start the assistant server.");
					_process = process;
					_processJob.Add(process);
					_processInJob = true;
					process.BeginOutputReadLine();
					process.BeginErrorReadLine();
				}

				Task exited = process.WaitForExitAsync();
				Task timeout = Task.Delay(TimeSpan.FromSeconds(90), _shutdown.Token);
				Task completed = await Task.WhenAny(readySignal.Task, exited, timeout);
				_shutdown.Token.ThrowIfCancellationRequested();
				if (completed == exited)
				{
					process.WaitForExit();
					throw new InvalidOperationException("The assistant server exited before starting.\n" + Output());
				}
				if (completed == timeout)
					throw new TimeoutException("The assistant server did not start within 90 seconds.\n" + Output());

				_ready = true;
				if (process.HasExited)
					throw new InvalidOperationException("The assistant server stopped during startup.\n" + Output());
			}
			catch (Exception ex)
			{
				_backendLogs.Append($"{DateTimeOffset.Now:O} Assistant startup failed: {ex}");
				StopProcess();
				process.Dispose();
				await _api.StopAsync();
				_backendLogs.Append($"{DateTimeOffset.Now:O} Backend stopped.");
				_shutdown.Token.ThrowIfCancellationRequested();
				throw;
			}
		}

		private string FindFrontend()
		{
			for (var dir = new DirectoryInfo(_baseDirectory); dir != null; dir = dir.Parent)
			{
				string frontend = Path.Combine(dir.FullName, "Modules", "AiAssistant", "Frontend");
				if (File.Exists(Path.Combine(frontend, "package.json"))) return frontend;
			}
			throw new DirectoryNotFoundException("The AI assistant frontend module was not found.");
		}

		public async Task StopAsync()
		{
			_hotkeys.SetAvailable(false);
			await Task.Run(StopProcess);
			await _api.StopAsync();
			_backendLogs.Append($"{DateTimeOffset.Now:O} Backend stopped.");
		}

		private void RecordOutput(string line)
		{
			if (line == null) return;
			line = NormalizeProcessOutput(line);
			if (line.Length == 0) return;
			lock (_output)
			{
				_output.AppendLine(line);
				if (_output.Length > 16000) _output.Remove(0, _output.Length - 16000);
			}
		}

		internal static string NormalizeProcessOutput(string line)
		{
			string withoutTerminalEscapes = TerminalEscapeSequence.Replace(line, string.Empty);
			return string.Concat(withoutTerminalEscapes.Where(character => !char.IsControl(character) || character == '\t'));
		}

		private string Output()
		{
			lock (_output) return _output.ToString().Trim();
		}

		private void StopProcess()
		{
			lock (_processLock)
			{
				_stopping = true;
				_ready = false;
				_processJob?.Dispose();
				_processJob = null;
				if (_process == null) return;
				try
				{
					if (!_processInJob && !_process.HasExited)
						_process.Kill(entireProcessTree: true);
					_process.WaitForExit();
				}
				finally
				{
					_process.Dispose();
					_process = null;
					_processInJob = false;
				}
			}
		}

		public void Dispose()
		{
			_hotkeys.SetAvailable(false);
			_shutdown.Cancel();
			StopProcess();
			_api.Dispose();
		}
	}
}
