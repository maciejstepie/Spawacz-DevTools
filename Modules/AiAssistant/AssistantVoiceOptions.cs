namespace Spawacz_DevTools
{
	internal sealed class AssistantVoiceOptions
	{
		public bool GlobalHotkeyEnabled { get; init; }
		public string GlobalHotkey { get; init; } = "Ctrl+Shift+Space";
		public bool ContinuousListening { get; init; }
		public bool WakeWordEnabled { get; init; }
		public string WakeWord { get; init; } = "asystencie";
	}
}
