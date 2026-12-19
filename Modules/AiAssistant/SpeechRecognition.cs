using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Whisper.net;
using Whisper.net.LibraryLoader;

namespace Spawacz_DevTools
{
	internal sealed class SpeechRecognition
	{
		private readonly string _baseDirectory;
		private static bool _preferCuda;

		public static void ConfigureRuntime(bool preferCuda)
		{
			if (RuntimeOptions.LoadedLibrary != null)
				throw new InvalidOperationException("Restart DevTools before changing the speech recognition runtime.");
			_preferCuda = preferCuda;
			RuntimeOptions.RuntimeLibraryOrder = preferCuda
				? new List<RuntimeLibrary> { RuntimeLibrary.Cuda12, RuntimeLibrary.CpuNoAvx }
				: new List<RuntimeLibrary> { RuntimeLibrary.CpuNoAvx };
		}

		public static object RuntimeStatus() => new
		{
			requested = _preferCuda ? "NVIDIA CUDA" : "CPU",
			loaded = RuntimeOptions.LoadedLibrary?.ToString(),
			cpuFallback = _preferCuda && RuntimeOptions.LoadedLibrary == RuntimeLibrary.CpuNoAvx,
			information = RuntimeOptions.LoadedLibrary == null ? null : WhisperFactory.GetRuntimeInfo()
		};

		public SpeechRecognition(string baseDirectory) => _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;

		public async Task<string> TranscribeAsync(byte[] audio, string language, string modelName, CancellationToken cancellationToken)
		{
			string model = FindModel(modelName);
			using var factory = WhisperFactory.FromPath(model, new WhisperFactoryOptions { UseGpu = _preferCuda });
			await using var processor = factory.CreateBuilder().WithLanguage(language).Build();
			using var stream = new MemoryStream(audio);
			var result = new StringBuilder();
			await foreach (var segment in processor.ProcessAsync(stream, cancellationToken))
				result.Append(segment.Text);
			string text = result.ToString().Trim();
			if (text.Length == 0) throw new InvalidOperationException("No speech was recognized.");
			return text;
		}

		public static bool IsSupportedModel(string modelName) => modelName == "base" || modelName == "small";

		public bool IsModelAvailable(string modelName)
		{
			try { FindModel(modelName); return true; }
			catch (FileNotFoundException) { return false; }
		}

		private string FindModel(string modelName)
		{
			if (!IsSupportedModel(modelName)) throw new ArgumentException("Unsupported Whisper model.", nameof(modelName));
			for (var dir = new DirectoryInfo(_baseDirectory); dir != null; dir = dir.Parent)
			{
				string module = Path.Combine(dir.FullName, "Modules", "AiAssistant");
				if (File.Exists(Path.Combine(module, "Frontend", "package.json")))
				{
					string model = Path.Combine(module, "Runtime", "whisper", "ggml-" + modelName + ".bin");
					if (File.Exists(model)) return model;
					break;
				}
			}
			throw new FileNotFoundException("The selected Whisper " + modelName + " model is missing. See the DevTools README for setup.");
		}
	}
}
