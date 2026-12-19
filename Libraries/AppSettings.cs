using System;
using System.IO;
using System.Text.Json;

namespace Spawacz_DevTools
{
	internal class AppSettings
	{
		public string Language { get; set; } = "pl";
		public bool DarkMode { get; set; } = false;
		public bool CloseToTray { get; set; } = true;
		public bool StartMinimized { get; set; } = false;
		public string VpnTunnel { get; set; } = "vpn-configuration-maciej";
		public int AssistantFrontendPort { get; set; } = 21377;
		public bool AssistantGlobalHotkeyEnabled { get; set; } = false;
		public string AssistantGlobalHotkey { get; set; } = "Ctrl+Shift+Space";
		public bool AssistantContinuousListening { get; set; } = false;
		public bool AssistantWakeWordEnabled { get; set; } = false;
		public string AssistantWakeWord { get; set; } = "asystencie";
		public string AssistantSystemPrompt { get; set; } = "";
		public string AssistantPreset { get; set; } = "Default";
		public bool AssistantDiagnosticLogging { get; set; } = false;
		public bool AssistantWhisperCuda { get; set; } = false;

		public AssistantChatOptions ChatOptions() => new AssistantChatOptions
		{
			SystemPrompt = AssistantSystemPrompt,
			Preset = AssistantPreset,
			DiagnosticLogging = AssistantDiagnosticLogging
		};

		public AssistantVoiceOptions VoiceOptions() => new AssistantVoiceOptions
		{
			GlobalHotkeyEnabled = AssistantGlobalHotkeyEnabled,
			GlobalHotkey = AssistantGlobalHotkey,
			ContinuousListening = AssistantContinuousListening,
			WakeWordEnabled = AssistantWakeWordEnabled,
			WakeWord = AssistantWakeWord
		};

		private static readonly string FilePath = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Spawacz DevTools", "settings.json");

		public static AppSettings Current { get; private set; } = Load();

		private static AppSettings Load()
		{
			try
			{
				if (File.Exists(FilePath))
					return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
			}
			catch { /* corrupted file - fall back to defaults */ }
			return new AppSettings();
		}

		public void Save()
		{
			Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
			File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
		}

		public static void Update(AppSettings settings)
		{
			settings.Save();
			Current = settings;
		}
	}
}
