using Microsoft.Win32;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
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
			using RegistryKey legacy = Registry.CurrentUser.OpenSubKey(SettingsKey, true)
				?? throw new InvalidOperationException("Internet settings are not available.");
			if (enable && string.IsNullOrWhiteSpace(legacy.GetValue("AutoConfigURL") as string))
			{
				string url = ExtractScriptUrl(data);
				if (string.IsNullOrWhiteSpace(url))
					throw new InvalidOperationException("The proxy setup script URL is not configured.");
				legacy.SetValue("AutoConfigURL", url);
			}

			data[8] = enable ? (byte)(data[8] | ScriptFlag) : (byte)(data[8] & ~ScriptFlag);
			uint version = BitConverter.ToUInt32(data, 4);
			Array.Copy(BitConverter.GetBytes(unchecked(version + 1)), 0, data, 4, sizeof(uint));
			key.SetValue("DefaultConnectionSettings", data, RegistryValueKind.Binary);

			if (!InternetSetOption(IntPtr.Zero, 39, IntPtr.Zero, 0))
				throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not apply the proxy settings.");
			if (!InternetSetOption(IntPtr.Zero, 37, IntPtr.Zero, 0))
				throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not refresh the proxy settings.");
			return enable;
		}

		private static string ExtractScriptUrl(byte[] d)
		{
			int position = 12;
			SkipConnectionString(d, ref position);
			SkipConnectionString(d, ref position);
			int length = ReadConnectionStringLength(d, ref position);
			if (length > d.Length - position)
				throw new InvalidDataException("The proxy setup script data is incomplete.");
			return length > 0 ? System.Text.Encoding.ASCII.GetString(d, position, length).TrimEnd('\0') : null;
		}

		private static void SkipConnectionString(byte[] data, ref int position)
		{
			int length = ReadConnectionStringLength(data, ref position);
			if (length > data.Length - position)
				throw new InvalidDataException("The proxy connection settings are incomplete.");
			position += length;
		}

		private static int ReadConnectionStringLength(byte[] data, ref int position)
		{
			if (position < 0 || data.Length - position < sizeof(int))
				throw new InvalidDataException("The proxy connection settings are invalid.");
			int length = BitConverter.ToInt32(data, position);
			position += sizeof(int);
			if (length < 0)
				throw new InvalidDataException("The proxy connection settings contain an invalid string length.");
			return length;
		}

		public static bool IsVpnEnabled(string tunnel)
		{
			using Process p = Process.Start(new ProcessStartInfo("sc.exe", $"query \"WireGuardTunnel${tunnel}\"")
			{
				RedirectStandardOutput = true,
				UseShellExecute = false,
				CreateNoWindow = true
			});
			string output = p.StandardOutput.ReadToEnd();
			p.WaitForExit();
			return output.IndexOf("RUNNING", StringComparison.OrdinalIgnoreCase) >= 0;
		}

		/// <summary>Installs or removes the WireGuard tunnel service (asks for elevation). Returns false if the user declined.</summary>
		public static bool SetVpn(string tunnel, bool enable)
		{
			string installDir = FindWireGuardInstallDirectory();
			string wireGuardExe = Path.Combine(installDir, "wireguard.exe");
			if (!File.Exists(wireGuardExe))
				throw new InvalidOperationException("WireGuard is not installed.");

			string args;
			if (enable)
			{
				string configDir = Path.Combine(installDir, "Data", "Configurations");
				string protectedConfig = Path.Combine(configDir, tunnel + ".conf.dpapi");
				// WireGuard protects this file with ACLs; the elevated process must check and read it.
				args = $"/installtunnelservice \"{protectedConfig}\"";
			}
			else
			{
				args = $"/uninstalltunnelservice \"{tunnel}\"";
			}
			try
			{
				using Process p = Process.Start(new ProcessStartInfo(wireGuardExe, args)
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

		private static string FindWireGuardInstallDirectory()
		{
			string[] programFiles =
			{
				Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
				Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
			};
			foreach (string directory in programFiles)
			{
				if (string.IsNullOrWhiteSpace(directory)) continue;
				string installDir = Path.Combine(directory, "WireGuard");
				if (File.Exists(Path.Combine(installDir, "wireguard.exe")))
					return installDir;
			}
			throw new InvalidOperationException("WireGuard is not installed in the standard Program Files location.");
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
