using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Spawacz_DevTools
{
	internal static class SystemTools
	{
		private const string ConnectionsKey = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings\Connections";
		private const string SettingsKey = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
		private const byte ScriptFlag = 0x04;

		[DllImport("wininet.dll", SetLastError = true)]
		private static extern bool InternetSetOption(IntPtr hInternet, int option, IntPtr buffer, int length);

		/// <summary>Reads the "Use setup script" state; null if it cannot be determined.</summary>
		public static bool? IsProxyScriptEnabled()
		{
			using RegistryKey key = Registry.CurrentUser.OpenSubKey(ConnectionsKey);
			return key?.GetValue("DefaultConnectionSettings") is byte[] data && data.Length > 8
				? (data[8] & ScriptFlag) != 0
				: null;
		}

		/// <summary>Toggles "Use setup script" while keeping the configured script URL. Returns the new state.</summary>
		public static bool ToggleProxyScript()
		{
			using RegistryKey key = Registry.CurrentUser.OpenSubKey(ConnectionsKey, true)
				?? throw new InvalidOperationException("Proxy settings not found in registry.");
			if (key.GetValue("DefaultConnectionSettings") is not byte[] data || data.Length <= 8)
				throw new InvalidOperationException("Proxy settings are not configured.");

			bool enable = (data[8] & ScriptFlag) == 0;
			data[8] = enable ? (byte)(data[8] | ScriptFlag) : (byte)(data[8] & ~ScriptFlag);
			data[4]++; // version counter, Windows expects it to change
			key.SetValue("DefaultConnectionSettings", data, RegistryValueKind.Binary);

			// Keep the legacy per-user value in sync (used by browsers/WinINET readers)
			using RegistryKey legacy = Registry.CurrentUser.OpenSubKey(SettingsKey, true);
			if (!enable)
			{
				legacy?.DeleteValue("AutoConfigURL", false);
			}
			else if (legacy != null && legacy.GetValue("AutoConfigURL") == null)
			{
				string url = ExtractScriptUrl(data);
				if (url != null) legacy.SetValue("AutoConfigURL", url);
			}

			InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0); // SETTINGS_CHANGED
			InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0); // REFRESH
			return enable;
		}

		private static string ExtractScriptUrl(byte[] d)
		{
			try
			{
				int pos = 12;
				int len = BitConverter.ToInt32(d, pos); pos += 4 + len; // proxy server
				len = BitConverter.ToInt32(d, pos); pos += 4 + len;     // bypass list
				len = BitConverter.ToInt32(d, pos); pos += 4;           // script url
				return len > 0 ? System.Text.Encoding.ASCII.GetString(d, pos, len) : null;
			}
			catch { return null; }
		}

		private const string WireGuardExe = @"C:\Program Files\WireGuard\wireguard.exe";
		private const string WireGuardConfigDir = @"C:\Program Files\WireGuard\Data\Configurations";

		public static bool IsVpnEnabled(string tunnel)
		{
			try
			{
				using Process p = Process.Start(new ProcessStartInfo("sc.exe", $"query \"WireGuardTunnel${tunnel}\"")
				{
					RedirectStandardOutput = true,
					UseShellExecute = false,
					CreateNoWindow = true
				});
				string output = p.StandardOutput.ReadToEnd();
				p.WaitForExit();
				return output.Contains("RUNNING");
			}
			catch { return false; }
		}

		/// <summary>Installs or removes the WireGuard tunnel service (asks for elevation). Returns false if the user declined.</summary>
		public static bool SetVpn(string tunnel, bool enable)
		{
			if (!System.IO.File.Exists(WireGuardExe))
				throw new InvalidOperationException("WireGuard is not installed.");

			string conf = System.IO.Path.Combine(WireGuardConfigDir, tunnel + ".conf.dpapi");
			string args = enable
				? $"/installtunnelservice \"{conf}\""
				: $"/uninstalltunnelservice {tunnel}";
			try
			{
				using Process p = Process.Start(new ProcessStartInfo(WireGuardExe, args)
				{
					Verb = "runas",
					UseShellExecute = true,
					WindowStyle = ProcessWindowStyle.Hidden
				});
				p.WaitForExit();
				return true;
			}
			catch (Win32Exception) // UAC cancelled
			{
				return false;
			}
		}

		/// <summary>Resyncs the clock via Windows Time (asks for elevation). Returns false if the user declined.</summary>
		public static bool SyncTime(string server = "time.windows.com")
		{
			string args = $"/c sc query w32time | find \"RUNNING\" >nul || net start w32time & " +
				$"w32tm /config /manualpeerlist:{server} /syncfromflags:manual /update & w32tm /resync /force";
			try
			{
				using Process p = Process.Start(new ProcessStartInfo("cmd.exe", args)
				{
					Verb = "runas",
					UseShellExecute = true,
					WindowStyle = ProcessWindowStyle.Hidden
				});
				p.WaitForExit();
				return p.ExitCode == 0;
			}
			catch (Win32Exception) // UAC cancelled
			{
				return false;
			}
		}
	}
}
