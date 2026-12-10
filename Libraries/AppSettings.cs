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
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
				File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
			}
			catch { /* settings are non-critical */ }
		}
	}
}
