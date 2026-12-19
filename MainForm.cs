using Spawacz_DevTools_Library;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	public partial class MainForm : Form
	{
		private enum AssistantStatus { Stopped, Starting, Ready, Stopping, Failed, UnexpectedExit }

		private NotifyIcon _tray;
		private ToolStripMenuItem _proxyItem;
		private Button _proxyButton;
		private Button _syncButton;
		private Button _vpnButton;
		private ToolStripMenuItem _vpnItem;
		private bool _vpnBusy;
		private bool _exiting;
		private bool _firstShow = true;
		private readonly AssistantVoiceOptions _voiceOptions = AppSettings.Current.VoiceOptions();
		private readonly AssistantServer _assistant = new AssistantServer(frontendPort: AppSettings.Current.AssistantFrontendPort,
			voiceOptions: AppSettings.Current.VoiceOptions(), chatOptions: AppSettings.Current.ChatOptions());
		private GlobalPushToTalk _globalPushToTalk;
		private Button _assistantButton;
		private Button _assistantRestartButton;
		private Button _assistantOpenButton;
		private Label _assistantStatusLabel;
		private Label _backendStatusLabel;
		private Label _ollamaStatusLabel;
		private AssistantStatus _assistantStatus = AssistantStatus.Stopped;
		private bool _assistantBusy;
		private bool? _frontendOnline;
		private bool? _backendOnline = false;
		private bool? _ollamaOnline;
		private readonly AssistantStatusMonitor _statusMonitor = new AssistantStatusMonitor(frontendPort: AppSettings.Current.AssistantFrontendPort);
		private readonly CancellationTokenSource _statusCancellation = new CancellationTokenSource();
		private readonly System.Windows.Forms.Timer _statusTimer = new System.Windows.Forms.Timer { Interval = 5000 };
		private bool _checkingStatus;

		public MainForm()
		{
			InitializeComponent();
			_assistant.UnexpectedExit += AssistantUnexpectedExit;
			Icon = AppIcon.Icon;
			InitTray();
			BuildUi();
			_statusTimer.Tick += async (s, e) => await RefreshAssistantStatusAsync();
			_statusTimer.Start();
			Shown += async (s, e) => await RefreshAssistantStatusAsync();
		}

		protected override void SetVisibleCore(bool value)
		{
			if (_firstShow)
			{
				_firstShow = false;
				if (AppSettings.Current.StartMinimized) value = false;
			}
			base.SetVisibleCore(value);
		}

		#region UI

		private static Color DashboardBack => Theme.Dark ? Color.FromArgb(25, 34, 31) : Color.FromArgb(243, 245, 240);
		private static Color DashboardSurface => Theme.Dark ? Color.FromArgb(36, 48, 43) : Color.White;
		private static Color DashboardText => Theme.Dark ? Color.FromArgb(231, 238, 233) : Color.FromArgb(36, 45, 42);
		private static Color DashboardMuted => Theme.Dark ? Color.FromArgb(169, 187, 176) : Color.FromArgb(100, 116, 106);
		private static Color DashboardBorder => Theme.Dark ? Color.FromArgb(62, 79, 70) : Color.FromArgb(219, 228, 221);
		private static Color DashboardAccent => Color.FromArgb(4, 120, 87);
		private static Color DashboardHover => Theme.Dark ? Color.FromArgb(54, 74, 63) : Color.FromArgb(235, 244, 237);

		private sealed class DashboardButton : Button
		{
			protected override void OnPaint(PaintEventArgs e)
			{
				base.OnPaint(e);
				if (Enabled) return;

				using var background = new SolidBrush(BackColor);
				e.Graphics.FillRectangle(background, ClientRectangle);
				if (FlatAppearance.BorderSize > 0 && Width > 1 && Height > 1)
				{
					using var border = new Pen(FlatAppearance.BorderColor);
					e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
				}
				var bounds = Rectangle.Inflate(ClientRectangle, -4, -2);
				TextRenderer.DrawText(e.Graphics, Text, Font, bounds, DashboardMuted,
					TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
			}
		}

		private void BuildUi()
		{
			SuspendLayout();
			while (Controls.Count > 0) Controls[0].Dispose();

			var header = new Panel { Dock = DockStyle.Top, Height = 84 };
			var logo = new PictureBox
			{
				Image = AppIcon.Draw(40), SizeMode = PictureBoxSizeMode.AutoSize,
				Location = new Point(26, 22)
			};
			header.Controls.Add(logo);
			header.Controls.Add(new Label
			{
				Text = "Spawacz DevTools", AutoSize = true,
				Font = new Font("Segoe UI Semibold", 16f), Location = new Point(80, 14), Tag = "keep",
				ForeColor = DashboardText, BackColor = Color.Transparent
			});
			header.Controls.Add(new Label
			{
				Text = Localizer.T("Everyday developer toolbox"), ForeColor = DashboardMuted, AutoSize = true,
				Location = new Point(82, 48), BackColor = Color.Transparent, Tag = "keep"
			});

			Controls.Add(SectionLabel(Localizer.T("Tools"), 24, 106));
			var cleaner = AddCard(Controls, "PowerShell history cleaner", 24, 138, 188, 96, () => OpenTool(new PowerShellCleanerForm()));
			var downloader = AddCard(Controls, "Downloader", 224, 138, 188, 96, () => OpenTool(new DownloaderForm()));
			var base64 = AddCard(Controls, "Base64 converter", 424, 138, 188, 96, () => OpenTool(new Base64Form()));

			var assistantPanel = new Panel { Location = new Point(632, 106), Size = new Size(304, 354), BorderStyle = BorderStyle.FixedSingle };
			Controls.Add(assistantPanel);
			assistantPanel.Controls.Add(SectionLabel(Localizer.T("AI assistant"), 20, 18));
			assistantPanel.Controls.Add(new Label
			{
				Text = Localizer.T("Manage your local assistant"), Location = new Point(22, 48),
				AutoSize = true, ForeColor = DashboardMuted, BackColor = Color.Transparent, Tag = "keep"
			});
			assistantPanel.Controls.Add(new Label
			{
				Text = Localizer.T("Service status"), Location = new Point(22, 91),
				AutoSize = true, Font = new Font("Segoe UI Semibold", 9f),
				ForeColor = DashboardMuted, BackColor = Color.Transparent, Tag = "keep"
			});
			_assistantStatusLabel = new Label
			{
				Location = new Point(22, 120), Size = new Size(258, 35),
				Font = new Font("Segoe UI", 9.5f), ForeColor = DashboardText, Tag = "keep"
			};
			_backendStatusLabel = new Label { Location = new Point(22, 158), Size = new Size(258, 24), Font = _assistantStatusLabel.Font, ForeColor = DashboardText, Tag = "keep" };
			_ollamaStatusLabel = new Label { Location = new Point(22, 184), Size = new Size(258, 24), Font = _assistantStatusLabel.Font, ForeColor = DashboardText, Tag = "keep" };
			assistantPanel.Controls.AddRange(new Control[] { _assistantStatusLabel, _backendStatusLabel, _ollamaStatusLabel });
			_assistantButton = AddCard(assistantPanel.Controls, "Start", 20, 214, 126, 38, ToggleAssistant);
			_assistantRestartButton = AddCard(assistantPanel.Controls, "Restart", 156, 214, 126, 38, RestartAssistant);
			_assistantOpenButton = AddCard(assistantPanel.Controls, "Open in browser", 20, 258, 262, 38, OpenAssistant);
			var assistantSettings = AddCard(assistantPanel.Controls, "Settings", 20, 302, 126, 38, OpenAssistantSettings);
			var assistantLogs = AddCard(assistantPanel.Controls, "Logs", 156, 302, 126, 38, OpenAssistantLogs);
			UpdateAssistantLabels();

			Controls.Add(SectionLabel(Localizer.T("Quick actions"), 24, 255));
			_syncButton = AddCard(Controls, "Sync time", 24, 287, 188, 58, SyncTime);
			_proxyButton = AddCard(Controls, "Proxy script", 224, 287, 188, 58, ToggleProxy);
			_vpnButton = AddCard(Controls, "VPN", 424, 287, 188, 58, ToggleVpn);

			Controls.Add(SectionLabel(Localizer.T("Settings"), 24, 368));
			var settings = AddCard(Controls, "Settings", 24, 400, 188, 60, OpenSettings);

			Controls.Add(header);
			Theme.Apply(this);
			BackColor = DashboardBack;
			header.BackColor = DashboardSurface;
			logo.BackColor = DashboardSurface;
			assistantPanel.BackColor = DashboardSurface;
			foreach (Button button in new[] { cleaner, downloader, base64, _syncButton, _proxyButton, _vpnButton, settings, _assistantRestartButton, _assistantOpenButton, assistantSettings, assistantLogs })
				StyleDashboardButton(button);
			StyleDashboardButton(_assistantButton, primary: true);
			UpdateProxyUi();
			UpdateVpnUi();
			ResumeLayout(true);
		}

		private Label SectionLabel(string text, int x, int y) => new Label
		{
			Text = text, AutoSize = true, Location = new Point(x, y),
			Font = new Font("Segoe UI Semibold", 11f), ForeColor = DashboardText,
			BackColor = Color.Transparent, Tag = "keep"
		};

		private Button AddCard(Control.ControlCollection parent, string englishText, int x, int y, int w, int h, Action onClick)
		{
			var b = new DashboardButton
			{
				Text = Localizer.T(englishText), Location = new Point(x, y), Size = new Size(w, h),
				Font = new Font("Segoe UI Semibold", 10f), Tag = englishText
			};
			b.Click += (s, e) => onClick();
			parent.Add(b);
			return b;
		}

		private static void StyleDashboardButton(Button button, bool primary = false, bool active = false)
		{
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderSize = primary ? 0 : 1;
			button.FlatAppearance.BorderColor = active ? DashboardAccent : DashboardBorder;
			button.BackColor = primary ? DashboardAccent : active ? DashboardHover : DashboardSurface;
			button.ForeColor = primary ? Color.White : active ? (Theme.Dark ? Color.FromArgb(134, 239, 172) : DashboardAccent) : DashboardText;
			button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(5, 150, 105) : DashboardHover;
			button.FlatAppearance.MouseDownBackColor = primary ? Color.FromArgb(6, 95, 70) : DashboardBorder;
			button.UseVisualStyleBackColor = false;
			button.Cursor = Cursors.Hand;
		}

		private void OpenSettings()
		{
			using var settings = new SettingsForm();
			Theme.Apply(settings);
			if (settings.ShowDialog(this) == DialogResult.OK) RefreshEverything();
		}

		private void OpenAssistantSettings()
		{
			using var settings = new SettingsForm(assistantSettings: true);
			Theme.Apply(settings);
			if (settings.ShowDialog(this) == DialogResult.OK) RefreshEverything();
		}

		private void OpenAssistantLogs()
		{
			using var logs = new AssistantLogsForm(_assistant);
			logs.ShowDialog(this);
		}

		private void RefreshEverything()
		{
			BuildUi();
			BuildTrayMenu();
			foreach (Form f in Application.OpenForms)
			{
				if (f == this) continue;
				Theme.Apply(f);
				Localizer.Apply(f);
			}
		}

		private void OpenTool(Form form)
		{
			Theme.Apply(form);
			Localizer.Apply(form);
			form.Show();
		}

		#endregion

		#region Tray

		private void InitTray()
		{
			_tray = new NotifyIcon { Icon = AppIcon.Icon, Text = "Spawacz DevTools", Visible = true };
			_tray.DoubleClick += (s, e) => ShowMain();
			BuildTrayMenu();
		}

		private void BuildTrayMenu()
		{
			var menu = new ContextMenuStrip();
			menu.Items.Add(Localizer.T("Open Spawacz DevTools"), null, (s, e) => ShowMain());
			menu.Items.Add(new ToolStripSeparator());
			menu.Items.Add(Localizer.T("PowerShell history cleaner"), null, (s, e) => OpenTool(new PowerShellCleanerForm()));
			menu.Items.Add(Localizer.T("Downloader"), null, (s, e) => OpenTool(new DownloaderForm()));
			menu.Items.Add(Localizer.T("Base64 converter"), null, (s, e) => OpenTool(new Base64Form()));
			menu.Items.Add(Localizer.T("AI assistant"), null, (s, e) => OpenAssistant());
			menu.Items.Add(Localizer.T("Settings"), null, (s, e) => OpenSettings());
			menu.Items.Add(new ToolStripSeparator());
			menu.Items.Add(Localizer.T("Sync time"), null, (s, e) => SyncTime());
			_proxyItem = new ToolStripMenuItem(Localizer.T("Proxy script"), null, (s, e) => ToggleProxy());
			menu.Items.Add(_proxyItem);
			_vpnItem = new ToolStripMenuItem(Localizer.T("VPN"), null, (s, e) => ToggleVpn());
			menu.Items.Add(_vpnItem);
			menu.Items.Add(new ToolStripSeparator());
			menu.Items.Add(Localizer.T("Exit"), null, (s, e) => { _exiting = true; Close(); });
			menu.Opening += (s, e) => { UpdateProxyUi(); UpdateVpnUi(); };

			var old = _tray.ContextMenuStrip;
			_tray.ContextMenuStrip = menu;
			old?.Dispose();
		}

		private void ShowMain()
		{
			Show();
			WindowState = FormWindowState.Normal;
			Activate();
		}

		private void Notify(string title, string message, ToolTipIcon icon)
			=> _tray.ShowBalloonTip(2000, Localizer.T(title), Localizer.T(message), icon);

		#endregion

		#region Actions

		private async void OpenAssistant() => await RunAssistantActionAsync(openBrowser: true);

		private async void ToggleAssistant() => await RunAssistantActionAsync(stop: _assistantStatus == AssistantStatus.Ready);

		private async void RestartAssistant() => await RunAssistantActionAsync(restart: true);

		private async Task RunAssistantActionAsync(bool stop = false, bool restart = false, bool openBrowser = false)
		{
			if (_assistantBusy) return;
			_assistantBusy = true;
			UpdateAssistantLabels();
			try
			{
				if (stop || restart)
				{
					SetAssistantStatus(AssistantStatus.Stopping);
					_globalPushToTalk?.Dispose();
					_globalPushToTalk = null;
					await _assistant.StopAsync();
					if (IsDisposed || _exiting) return;
					_frontendOnline = false;
					_backendOnline = false;
					SetAssistantStatus(AssistantStatus.Stopped);
					if (stop) return;
				}
				SetAssistantStatus(AssistantStatus.Starting);
				await _assistant.StartAsync();
				if (IsDisposed || _exiting) return;
				if (_voiceOptions.GlobalHotkeyEnabled && _globalPushToTalk == null)
				{
					try
					{
						_globalPushToTalk = new GlobalPushToTalk(_voiceOptions.GlobalHotkey, _assistant.PublishHotkey);
						_assistant.SetHotkeyAvailable(true);
					}
					catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is ArgumentException)
					{
						_tray.ShowBalloonTip(5000, Localizer.T("AI assistant"), ex.Message, ToolTipIcon.Error);
					}
				}
				_frontendOnline = true;
				SetAssistantStatus(AssistantStatus.Ready);
				_ = RefreshAssistantStatusAsync();
				if (openBrowser)
					Process.Start(new ProcessStartInfo { FileName = _assistant.Address, UseShellExecute = true });
			}
			catch (OperationCanceledException) when (_exiting) { }
			catch (Exception ex)
			{
				if (!IsDisposed && !_exiting)
				{
					bool startFailed = _assistantStatus != AssistantStatus.Ready;
					if (startFailed) SetAssistantStatus(AssistantStatus.Failed);
					_ = RefreshAssistantStatusAsync();
					MessageBox.Show(this, ex.Message, Localizer.T(stop || restart ? "Could not control AI assistant" :
						startFailed ? "Could not start AI assistant" : "Could not open AI assistant"),
						MessageBoxButtons.OK, MessageBoxIcon.Error);
				}
			}
			finally
			{
				_assistantBusy = false;
				if (!IsDisposed) UpdateAssistantLabels();
			}
		}

		private void SetAssistantStatus(AssistantStatus status)
		{
			_assistantStatus = status;
			UpdateAssistantLabels();
		}

		private void UpdateAssistantLabels()
		{
			if (_assistantButton != null && !_assistantButton.IsDisposed)
			{
				_assistantButton.Text = Localizer.T(_assistantStatus == AssistantStatus.Ready ? "Stop" : "Start");
				_assistantButton.Enabled = !_assistantBusy;
				_assistantRestartButton.Enabled = !_assistantBusy && (_assistant.IsFrontendReady || _assistant.IsBackendRunning);
				_assistantOpenButton.Enabled = !_assistantBusy && _assistantStatus == AssistantStatus.Ready;
			}
			if (_assistantStatusLabel != null && !_assistantStatusLabel.IsDisposed)
				_assistantStatusLabel.Text = Localizer.T(_assistantStatus switch
				{
					AssistantStatus.Stopped => "Frontend: stopped",
					AssistantStatus.Starting => "Frontend: starting...",
					AssistantStatus.Ready => _frontendOnline == false ? "Frontend: unresponsive" : "Frontend: ready",
					AssistantStatus.Stopping => "Frontend: stopping...",
					AssistantStatus.Failed => "Frontend: failed",
					AssistantStatus.UnexpectedExit => "Frontend: stopped unexpectedly",
					_ => throw new ArgumentOutOfRangeException()
				});
			if (_backendStatusLabel != null && !_backendStatusLabel.IsDisposed)
				_backendStatusLabel.Text = Localizer.T(_backendOnline == null ? "Backend: checking..." : _backendOnline.Value ? "Backend: online" : "Backend: offline");
			if (_ollamaStatusLabel != null && !_ollamaStatusLabel.IsDisposed)
				_ollamaStatusLabel.Text = Localizer.T(_ollamaOnline == null ? "Ollama: checking..." : _ollamaOnline.Value ? "Ollama: online" : "Ollama: offline");
		}

		private async Task RefreshAssistantStatusAsync()
		{
			if (_checkingStatus || _exiting) return;
			_checkingStatus = true;
			try
			{
				bool frontendOwned = _assistant.IsFrontendReady;
				bool backendOwned = _assistant.IsBackendRunning;
				CancellationToken token = _statusCancellation.Token;
				Task<bool> frontend = frontendOwned ? _statusMonitor.FrontendAsync(token) : Task.FromResult(false);
				Task<bool> backend = backendOwned ? _statusMonitor.BackendAsync(token) : Task.FromResult(false);
				Task<bool> ollama = _statusMonitor.OllamaAsync(token);
				await Task.WhenAll(frontend, backend, ollama);
				if (_exiting || IsDisposed) return;
				_frontendOnline = _assistant.IsFrontendReady ? (frontendOwned ? frontend.Result : null) : false;
				_backendOnline = _assistant.IsBackendRunning ? (backendOwned ? backend.Result : null) : false;
				_ollamaOnline = ollama.Result;
				UpdateAssistantLabels();
			}
			catch (OperationCanceledException) when (_statusCancellation.IsCancellationRequested) { }
			finally { _checkingStatus = false; }
		}

		private void AssistantUnexpectedExit()
		{
			if (_exiting || IsDisposed || !IsHandleCreated) return;
			try
			{
				BeginInvoke((Action)(() =>
				{
					if (!_exiting && !IsDisposed)
					{
						SetAssistantStatus(AssistantStatus.UnexpectedExit);
						_ = RefreshAssistantStatusAsync();
						Notify("AI assistant", "Assistant server stopped unexpectedly", ToolTipIcon.Error);
					}
				}));
			}
			catch (InvalidOperationException) when (IsDisposed || _exiting) { }
		}

		private void UpdateProxyUi()
		{
			bool? on = SystemTools.IsProxyScriptEnabled();
			string state = on == true ? "Proxy script: ON" : "Proxy script: OFF";
			if (_proxyItem != null)
			{
				_proxyItem.Checked = on == true;
				_proxyItem.Text = Localizer.T(on == true ? "Proxy script: ON (click to turn off)" : "Proxy script: OFF (click to turn on)");
			}
			if (_proxyButton != null)
			{
				_proxyButton.Text = Localizer.T(state);
				StyleDashboardButton(_proxyButton, active: on == true);
			}
		}

		private void UpdateVpnUi()
		{
			bool on = SystemTools.IsVpnEnabled(AppSettings.Current.VpnTunnel);
			if (_vpnItem != null)
			{
				_vpnItem.Checked = on;
				_vpnItem.Text = Localizer.T(on ? "VPN: ON (click to turn off)" : "VPN: OFF (click to turn on)");
			}
			if (_vpnButton != null)
			{
				_vpnButton.Text = Localizer.T(on ? "VPN: ON" : "VPN: OFF");
				StyleDashboardButton(_vpnButton, active: on);
			}
		}

		private async void ToggleVpn()
		{
			if (_vpnBusy) return;
			_vpnBusy = true;
			string tunnel = AppSettings.Current.VpnTunnel;
			bool target = !SystemTools.IsVpnEnabled(tunnel);
			try
			{
				bool ok = await System.Threading.Tasks.Task.Run(() =>
				{
					if (!SystemTools.SetVpn(tunnel, target)) return false;
					for (int i = 0; i < 20 && SystemTools.IsVpnEnabled(tunnel) != target; i++)
						System.Threading.Thread.Sleep(250);
					return SystemTools.IsVpnEnabled(tunnel) == target;
				});
				if (IsDisposed) return;
				UpdateVpnUi();
				if (!ok)
					Notify("VPN", "VPN failed or cancelled", ToolTipIcon.Warning);
			}
			catch (Exception ex)
			{
				_tray.ShowBalloonTip(3000, "VPN", ex.Message, ToolTipIcon.Error);
			}
			finally { _vpnBusy = false; }
		}

		private void ToggleProxy()
		{
			try
			{
				bool on = SystemTools.ToggleProxyScript();
				UpdateProxyUi();
				Notify("Proxy script", on ? "Enabled" : "Disabled", ToolTipIcon.Info);
			}
			catch (Exception ex)
			{
				_tray.ShowBalloonTip(3000, Localizer.T("Proxy script"), ex.Message, ToolTipIcon.Error);
			}
		}

		private async void SyncTime()
		{
			if (!_syncButton.Enabled) return;
			_syncButton.Enabled = false;
			string idle = _syncButton.Text;
			_syncButton.Text = Localizer.T("Syncing...");
			bool ok = await System.Threading.Tasks.Task.Run(() => SystemTools.SyncTime());
			if (IsDisposed) return;
			_syncButton.Text = idle;
			_syncButton.Enabled = true;
			Notify("Time sync", ok ? "Clock synchronized" : "Sync failed or cancelled", ok ? ToolTipIcon.Info : ToolTipIcon.Warning);
		}

		#endregion

		protected override void OnFormClosing(FormClosingEventArgs e)
		{
			if (!_exiting && AppSettings.Current.CloseToTray && e.CloseReason == CloseReason.UserClosing)
			{
				e.Cancel = true;
				Hide();
				return;
			}
			_exiting = true;
			_statusTimer.Stop();
			_statusTimer.Dispose();
			_statusCancellation.Cancel();
			_statusMonitor.Dispose();
			_globalPushToTalk?.Dispose();
			_assistant.SetHotkeyAvailable(false);
			if (_assistantStatus == AssistantStatus.Starting || _assistantStatus == AssistantStatus.Ready)
			{
				SetAssistantStatus(AssistantStatus.Stopping);
				_assistantStatusLabel?.Refresh();
			}
			_assistant.Dispose();
			_tray.Visible = false;
			_tray.Dispose();
			base.OnFormClosing(e);
		}
	}
}
