using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Spawacz_DevTools
{
	internal sealed class AssistantServer : IDisposable
	{
		public const string Address = "http://127.0.0.1:21377/";
		private readonly string _baseDirectory;
		private readonly AssistantApi _api;
		private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();
		private readonly StringBuilder _output = new StringBuilder();
		private readonly object _processLock = new object();
		private Process _process;
		private volatile bool _ready;
		private volatile bool _stopping;

		public event Action UnexpectedExit;
		public bool IsFrontendReady => _ready;
		public bool IsBackendRunning => _api.IsRunning;

		public AssistantServer(string baseDirectory = null)
		{
			_baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
			_api = new AssistantApi(_baseDirectory);
		}

		public async Task StartAsync()
		{
			lock (_processLock)
			{
				if (_process != null && !_process.HasExited && _ready) return;
			}
			StopProcess();
			_shutdown.Token.ThrowIfCancellationRequested();

			string frontend = FindFrontend();
			if (!File.Exists(Path.Combine(frontend, "node_modules", ".bin", "nuxt.cmd")))
				throw new InvalidOperationException("Frontend dependencies are missing. Run pnpm install in " + frontend);

			lock (_output) _output.Clear();
			_stopping = false;
			_ready = false;
			var readySignal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
			var start = new ProcessStartInfo
			{
				FileName = Environment.GetEnvironmentVariable("ComSpec") ?? "cmd.exe",
				WorkingDirectory = frontend,
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
			};
			start.ArgumentList.Add("/d");
			start.ArgumentList.Add("/s");
			start.ArgumentList.Add("/c");
			start.ArgumentList.Add("pnpm run dev --no-tui --strictPort --no-takeover --host 127.0.0.1 --port 21377");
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
				lock (_processLock)
				{
					_shutdown.Token.ThrowIfCancellationRequested();
					if (!process.Start())
						throw new InvalidOperationException("Could not start the assistant server.");
					_process = process;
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

				using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
				using HttpResponseMessage response = await client.GetAsync(Address, _shutdown.Token);
				response.EnsureSuccessStatusCode();
				_ready = true;
				if (process.HasExited)
					throw new InvalidOperationException("The assistant server stopped during startup.\n" + Output());
			}
			catch
			{
				StopProcess();
				process.Dispose();
				await _api.StopAsync();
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

		private void RecordOutput(string line)
		{
			if (line == null) return;
			lock (_output)
			{
				_output.AppendLine(line);
				if (_output.Length > 16000) _output.Remove(0, _output.Length - 16000);
			}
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
				if (_process == null) return;
				try
				{
					if (!_process.HasExited)
					{
						_process.Kill(entireProcessTree: true);
						_process.WaitForExit();
					}
				}
				finally
				{
					_process.Dispose();
					_process = null;
				}
			}
		}

		public void Dispose()
		{
			_shutdown.Cancel();
			StopProcess();
			_api.Dispose();
		}
	}
}
