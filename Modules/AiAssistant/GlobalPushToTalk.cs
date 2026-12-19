using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	internal sealed class GlobalPushToTalk : NativeWindow, IDisposable
	{
		private const int HotkeyMessage = 0x0312;
		private const int HotkeyId = 1;
		private const uint Control = 0x0002;
		private const uint Shift = 0x0004;
		private const uint Alt = 0x0001;
		private const uint NoRepeat = 0x4000;
		private readonly Action<bool> _changed;
		private readonly Timer _releaseTimer;
		private readonly int _key;
		private readonly int _modifier;
		private readonly bool _mouse;
		private bool _held;

		public GlobalPushToTalk(string shortcut, Action<bool> changed)
		{
			_changed = changed ?? throw new ArgumentNullException(nameof(changed));
			uint modifiers;
			switch (shortcut)
			{
				case "Ctrl+Shift+Space": modifiers = Control | Shift; _modifier = 0x10; _key = 0x20; break;
				case "Ctrl+Alt+Space": modifiers = Control | Alt; _modifier = 0x12; _key = 0x20; break;
				case "Ctrl+Shift+F9": modifiers = Control | Shift; _modifier = 0x10; _key = 0x78; break;
				case "Mouse 4": modifiers = 0; _key = 0x05; _mouse = true; break;
				case "Mouse 5": modifiers = 0; _key = 0x06; _mouse = true; break;
				default: throw new ArgumentException("Unsupported global hotkey.", nameof(shortcut));
			}
			_releaseTimer = new Timer { Interval = 30 };
			_releaseTimer.Tick += (sender, args) =>
			{
				if (_mouse)
				{
					if (Down(_key)) Press();
					else Release();
					return;
				}
				if (!Down(_key) || !Down(0x11) || !Down(_modifier)) Release();
			};
			if (_mouse)
			{
				_releaseTimer.Start();
				return;
			}
			CreateHandle(new CreateParams());
			if (!RegisterHotKey(Handle, HotkeyId, modifiers | NoRepeat, (uint)_key))
			{
				int error = Marshal.GetLastWin32Error();
				DestroyHandle();
				_releaseTimer.Dispose();
				throw new Win32Exception(error, "Could not register the global push-to-talk hotkey.");
			}
		}

		protected override void WndProc(ref Message message)
		{
			if (message.Msg == HotkeyMessage && message.WParam.ToInt32() == HotkeyId && !_held)
			{
				Press();
				_releaseTimer.Start();
			}
			base.WndProc(ref message);
		}

		private static bool Down(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

		private void Press()
		{
			if (_held) return;
			_held = true;
			_changed(true);
		}

		private void Release()
		{
			if (!_mouse) _releaseTimer.Stop();
			if (!_held) return;
			_held = false;
			_changed(false);
		}

		public void Dispose()
		{
			Release();
			if (!_mouse)
			{
				UnregisterHotKey(Handle, HotkeyId);
				DestroyHandle();
			}
			_releaseTimer.Dispose();
		}

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool UnregisterHotKey(IntPtr window, int id);

		[DllImport("user32.dll")]
		private static extern short GetAsyncKeyState(int key);
	}
}
