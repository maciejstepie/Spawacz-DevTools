using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	internal sealed class SettingsForm : Form
	{
		private readonly ComboBox _language;
		private readonly CheckBox _darkMode;
		private readonly CheckBox _closeToTray;
		private readonly CheckBox _startMinimized;
		private readonly NumericUpDown _frontendPort;
		private readonly CheckBox _globalHotkeyEnabled;
		private readonly ComboBox _globalHotkey;
		private readonly CheckBox _continuousListening;
		private readonly CheckBox _wakeWordEnabled;
		private readonly TextBox _wakeWord;
		private readonly ComboBox _preset;
		private readonly TextBox _systemPrompt;
		private readonly CheckBox _diagnosticLogging;
		private readonly CheckBox _whisperCuda;

		public SettingsForm()
		{
			var settings = AppSettings.Current;
			Text = Localizer.T("Settings");
			ClientSize = new Size(540, 720);
			FormBorderStyle = FormBorderStyle.FixedDialog;
			MaximizeBox = false;
			MinimizeBox = false;
			StartPosition = FormStartPosition.CenterParent;

			Controls.Add(new Label { Text = Localizer.T("Language"), AutoSize = true, Location = new Point(20, 24) });
			_language = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(180, 20), Width = 180 };
			_language.Items.AddRange(new object[] { "Polski", "English" });
			_language.SelectedIndex = settings.Language == "pl" ? 0 : 1;
			Controls.Add(_language);

			_darkMode = AddCheck("Dark mode", 62, settings.DarkMode);
			_closeToTray = AddCheck("Close to tray", 91, settings.CloseToTray);
			_startMinimized = AddCheck("Start minimized to tray", 120, settings.StartMinimized);
			Controls.Add(new Label
			{
				Text = Localizer.T("AI assistant"), AutoSize = true, Location = new Point(20, 162),
				Font = new Font("Segoe UI Semibold", 10f)
			});
			Controls.Add(new Label { Text = Localizer.T("Frontend port"), AutoSize = true, Location = new Point(20, 202) });
			_frontendPort = new NumericUpDown { Minimum = 1, Maximum = 65535, Location = new Point(180, 198), Width = 100 };
			if (settings.AssistantFrontendPort < 1 || settings.AssistantFrontendPort > 65535)
				throw new InvalidDataException("The configured assistant frontend port must be between 1 and 65535.");
			_frontendPort.Value = settings.AssistantFrontendPort;
			Controls.Add(_frontendPort);

			_globalHotkeyEnabled = AddCheck("Enable global push-to-talk", 238, settings.AssistantGlobalHotkeyEnabled);
			_globalHotkey = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(260, 234), Width = 180 };
			_globalHotkey.Items.AddRange(new object[] { "Ctrl+Shift+Space", "Ctrl+Alt+Space", "Ctrl+Shift+F9", "Mouse 4", "Mouse 5" });
			int hotkeyIndex = _globalHotkey.Items.IndexOf(settings.AssistantGlobalHotkey);
			if (hotkeyIndex < 0) throw new InvalidDataException("The configured assistant hotkey is invalid.");
			_globalHotkey.SelectedIndex = hotkeyIndex;
			Controls.Add(_globalHotkey);
			_continuousListening = AddCheck("Enable continuous listening", 276, settings.AssistantContinuousListening);
			_wakeWordEnabled = AddCheck("Require a wake phrase", 308, settings.AssistantWakeWordEnabled);
			_wakeWord = new TextBox { Location = new Point(260, 304), Width = 180, MaxLength = 80, Text = settings.AssistantWakeWord };
			Controls.Add(_wakeWord);
			Controls.Add(new Label
			{
				Text = Localizer.T("Listening works only while the browser page is open."),
				AutoSize = true, Location = new Point(20, 349)
			});

			Controls.Add(new Label { Text = Localizer.T("Default chat preset"), AutoSize = true, Location = new Point(20, 387) });
			_preset = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(260, 383), Width = 250 };
			foreach (string name in AssistantChatOptions.Presets.Keys) _preset.Items.Add(name);
			_preset.SelectedItem = settings.AssistantPreset;
			if (_preset.SelectedIndex < 0) throw new InvalidDataException("The configured assistant preset is invalid.");
			Controls.Add(_preset);
			Controls.Add(new Label { Text = Localizer.T("Global system prompt"), AutoSize = true, Location = new Point(20, 426) });
			_systemPrompt = new TextBox
			{
				Location = new Point(20, 450), Size = new Size(490, 100), Multiline = true,
				ScrollBars = ScrollBars.Vertical, MaxLength = 4000, Text = settings.AssistantSystemPrompt
			};
			Controls.Add(_systemPrompt);
			_diagnosticLogging = AddCheck("Save assistant diagnostic logs", 563, settings.AssistantDiagnosticLogging);
			Controls.Add(new Label
			{
				Text = Localizer.T("Logs contain transcripts, prompts and answers, but no audio."),
				Location = new Point(20, 590), Size = new Size(490, 32)
			});

			_whisperCuda = AddCheck("Prefer NVIDIA CUDA for speech recognition", 630, settings.AssistantWhisperCuda);
			var save = new Button { Text = Localizer.T("Save"), Location = new Point(344, 674), Size = new Size(80, 32) };
			save.Click += (sender, args) => SaveSettings();
			Controls.Add(save);
			var cancel = new Button { Text = Localizer.T("Cancel"), Location = new Point(434, 674), Size = new Size(80, 32), DialogResult = DialogResult.Cancel };
			Controls.Add(cancel);
			AcceptButton = save;
			CancelButton = cancel;
		}

		private CheckBox AddCheck(string text, int y, bool value)
		{
			var check = new CheckBox { Text = Localizer.T(text), AutoSize = true, Location = new Point(20, y), Checked = value };
			Controls.Add(check);
			return check;
		}

		private void SaveSettings()
		{
			int port = (int)_frontendPort.Value;
			if (port == 21378)
			{
				MessageBox.Show(this, Localizer.T("The frontend port must differ from the backend port."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			string wakeWord = _wakeWord.Text.Trim();
			if (_wakeWordEnabled.Checked && (wakeWord.Length == 0 || !System.Linq.Enumerable.Any(wakeWord, char.IsLetterOrDigit)))
			{
				MessageBox.Show(this, Localizer.T("Enter a wake phrase containing a letter or number."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
				return;
			}
			AppSettings old = AppSettings.Current;
			var settings = new AppSettings
			{
				Language = _language.SelectedIndex == 0 ? "pl" : "en",
				DarkMode = _darkMode.Checked,
				CloseToTray = _closeToTray.Checked,
				StartMinimized = _startMinimized.Checked,
				VpnTunnel = old.VpnTunnel,
				AssistantFrontendPort = port,
				AssistantGlobalHotkeyEnabled = _globalHotkeyEnabled.Checked,
				AssistantGlobalHotkey = (string)_globalHotkey.SelectedItem,
				AssistantContinuousListening = _continuousListening.Checked,
				AssistantWakeWordEnabled = _wakeWordEnabled.Checked,
				AssistantWakeWord = wakeWord,
				AssistantSystemPrompt = _systemPrompt.Text.Trim(),
				AssistantPreset = (string)_preset.SelectedItem,
				AssistantDiagnosticLogging = _diagnosticLogging.Checked,
				AssistantWhisperCuda = _whisperCuda.Checked
			};
			try { AppSettings.Update(settings); }
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				MessageBox.Show(this, ex.Message, Localizer.T("Could not save settings"), MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}
			if (port != old.AssistantFrontendPort || settings.AssistantGlobalHotkeyEnabled != old.AssistantGlobalHotkeyEnabled
				|| settings.AssistantGlobalHotkey != old.AssistantGlobalHotkey || settings.AssistantContinuousListening != old.AssistantContinuousListening
				|| settings.AssistantWakeWordEnabled != old.AssistantWakeWordEnabled || settings.AssistantWakeWord != old.AssistantWakeWord
				|| settings.AssistantSystemPrompt != old.AssistantSystemPrompt || settings.AssistantPreset != old.AssistantPreset
				|| settings.AssistantDiagnosticLogging != old.AssistantDiagnosticLogging || settings.AssistantWhisperCuda != old.AssistantWhisperCuda)
				MessageBox.Show(this, Localizer.T("Restart DevTools to apply assistant settings."), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
			DialogResult = DialogResult.OK;
			Close();
		}
	}
}
