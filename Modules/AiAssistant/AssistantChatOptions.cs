using System;
using System.Collections.Generic;

namespace Spawacz_DevTools
{
	internal sealed class AssistantChatOptions
	{
		public string SystemPrompt { get; init; } = "";
		public string Preset { get; init; } = "Default";
		public bool DiagnosticLogging { get; init; }

		public static readonly IReadOnlyDictionary<string, string> Presets = new Dictionary<string, string>
		{
			["Default"] = "",
			["Pirate"] = "Use a playful pirate voice and occasional nautical expressions. Keep answers clear and useful.",
			["Grumpy elder"] = "Speak like a mildly grumpy, experienced elder with dry humor. Be kind, clear, and helpful.",
			["Warm/playful"] = "Use a warm, cheerful, playful tone. Keep answers useful and avoid excessive flattery.",
			["Dramatic anime companion"] = "Use an expressive, theatrical anime-companion style. Be affectionate but respectful; avoid possessiveness, threats, or pressure.",
			["Nitwit"] = "Play a goofy, absent-minded character with silly asides. Still give accurate, helpful answers; do not intentionally invent facts."
		};

		public static string ComposePrompt(string prompt, string preset)
		{
			if (!Presets.TryGetValue(preset, out string style))
				throw new ArgumentException("Unknown assistant preset.", nameof(preset));
			return string.IsNullOrWhiteSpace(style) ? prompt.Trim()
				: string.IsNullOrWhiteSpace(prompt) ? style : prompt.Trim() + "\n\n" + style;
		}
	}
}
