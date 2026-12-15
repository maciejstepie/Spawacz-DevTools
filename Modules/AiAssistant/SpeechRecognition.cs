using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Whisper.net;

namespace Spawacz_DevTools
{
	internal sealed class SpeechRecognition
	{
		private readonly string _baseDirectory;

		public SpeechRecognition(string baseDirectory) => _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;

		public async Task<string> TranscribeAsync(byte[] audio, string language, CancellationToken cancellationToken)
		{
			string model = FindModel();
			using var factory = WhisperFactory.FromPath(model);
			using var processor = factory.CreateBuilder().WithLanguage(language).Build();
			using var stream = new MemoryStream(audio);
			var result = new StringBuilder();
			await foreach (var segment in processor.ProcessAsync(stream, cancellationToken))
				result.Append(segment.Text);
			string text = result.ToString().Trim();
			if (text.Length == 0) throw new InvalidOperationException("No speech was recognized.");
			return text;
		}

		private string FindModel()
		{
			for (var dir = new DirectoryInfo(_baseDirectory); dir != null; dir = dir.Parent)
			{
				string module = Path.Combine(dir.FullName, "Modules", "AiAssistant");
				if (File.Exists(Path.Combine(module, "Frontend", "package.json")))
				{
					string model = Path.Combine(module, "Runtime", "whisper", "ggml-base.bin");
					if (File.Exists(model)) return model;
					break;
				}
			}
			throw new FileNotFoundException("The local Whisper model is missing. See the DevTools README for setup.");
		}
	}
}
