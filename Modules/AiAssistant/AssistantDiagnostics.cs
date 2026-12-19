using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Spawacz_DevTools
{
	internal sealed class AssistantDiagnostics
	{
		private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);
		private readonly object _lock = new object();
		private readonly Queue<JsonElement> _entries = new Queue<JsonElement>();
		public bool Enabled { get; }
		public string FilePath { get; }
		public string Error { get; private set; }

		public AssistantDiagnostics(bool enabled, string directory = null)
		{
			Enabled = enabled;
			FilePath = Path.Combine(directory ?? Path.Combine(
				Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spawacz DevTools", "assistant-logs"), "assistant.jsonl");
		}

		public void Record(string kind, string requestId, object data)
		{
			if (!Enabled) return;
			JsonElement entry = JsonSerializer.SerializeToElement(new { timestamp = DateTimeOffset.UtcNow, kind, requestId, data }, JsonOptions);
			lock (_lock)
			{
				_entries.Enqueue(entry);
				while (_entries.Count > 100) _entries.Dequeue();
				try
				{
					Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
					if (File.Exists(FilePath) && new FileInfo(FilePath).Length >= 5 * 1024 * 1024)
						File.Move(FilePath, FilePath + ".previous", overwrite: true);
					File.AppendAllText(FilePath, entry.GetRawText() + Environment.NewLine);
					Error = null;
				}
				catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
				{
					Error = "Could not write diagnostic logs: " + ex.Message;
				}
			}
		}

		public object Snapshot()
		{
			lock (_lock) return new { enabled = Enabled, path = Enabled ? FilePath : null, error = Error, entries = _entries.ToArray() };
		}

		public void Clear()
		{
			lock (_lock)
			{
				if (Enabled)
				{
					File.Delete(FilePath);
					File.Delete(FilePath + ".previous");
				}
				_entries.Clear();
				Error = null;
			}
		}
	}
}
