using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Spawacz_DevTools
{
	internal sealed class PiperSpeech
	{
		private readonly string _baseDirectory;

		public PiperSpeech(string baseDirectory) => _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;

		public async Task<byte[]> SynthesizeAsync(string text, string language, CancellationToken cancellationToken)
		{
			string runtime = FindRuntime();
			string executable = Path.Combine(runtime, "piper", "piper_exe.exe");
			string voiceName = language == "pl" ? "pl_PL-gosia-medium" : "en_GB-alba-medium";
			string voice = Path.Combine(runtime, "voices", voiceName + ".onnx");
			if (!File.Exists(executable) || !File.Exists(voice) || !File.Exists(voice + ".json"))
				throw new FileNotFoundException("Native Piper or the selected voice is missing. See the DevTools README for setup.");

			string outputFile = Path.GetTempFileName();
			try
			{
				var start = new ProcessStartInfo
				{
					FileName = executable,
					WorkingDirectory = Path.GetDirectoryName(executable),
					UseShellExecute = false,
					CreateNoWindow = true,
					RedirectStandardInput = true,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					StandardInputEncoding = new UTF8Encoding(false),
					StandardOutputEncoding = Encoding.UTF8,
					StandardErrorEncoding = Encoding.UTF8
				};
				start.ArgumentList.Add("--model");
				start.ArgumentList.Add(voice);
				start.ArgumentList.Add("--output_file");
				start.ArgumentList.Add(outputFile);
				start.ArgumentList.Add("--json-input");

				using var process = new Process { StartInfo = start };
				using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
				timeout.CancelAfter(TimeSpan.FromMinutes(5));
				bool started = false;
				try
				{
					if (!process.Start()) throw new InvalidOperationException("Could not start Piper.");
					started = true;
					Task<string> stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
					Task<string> stderr = process.StandardError.ReadToEndAsync(timeout.Token);
					await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new { text }).AsMemory(), timeout.Token);
					process.StandardInput.Close();
					await process.WaitForExitAsync(timeout.Token);
					string errors = await stderr;
					await stdout;
					if (process.ExitCode != 0)
						throw new InvalidOperationException("Piper exited with code " + process.ExitCode + ": " + errors.Trim());
					byte[] audio = await File.ReadAllBytesAsync(outputFile, timeout.Token);
					if (audio.Length < 44 || Encoding.ASCII.GetString(audio, 0, 4) != "RIFF"
						|| Encoding.ASCII.GetString(audio, 8, 4) != "WAVE")
						throw new InvalidOperationException("Piper did not return valid WAV audio.");
					return audio;
				}
				catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
				{
					throw new InvalidOperationException("Piper speech generation timed out.");
				}
				finally
				{
					if (started && !process.HasExited)
					{
						process.Kill(entireProcessTree: true);
						process.WaitForExit();
					}
				}
			}
			finally { File.Delete(outputFile); }
		}

		private string FindRuntime()
		{
			for (var dir = new DirectoryInfo(_baseDirectory); dir != null; dir = dir.Parent)
			{
				string module = Path.Combine(dir.FullName, "Modules", "AiAssistant");
				if (File.Exists(Path.Combine(module, "Frontend", "package.json")))
					return Path.Combine(module, "Runtime");
			}
			throw new FileNotFoundException("The AI assistant module was not found.");
		}
	}
}
