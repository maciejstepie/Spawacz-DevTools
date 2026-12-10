using Spawacz_DevTools_Library;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	public partial class MainForm : Form
	{
		private NotifyIcon _tray;
		private ToolStripMenuItem _proxyItem;
		private Button _proxyButton;
		private Button _syncButton;
		private Button _vpnButton;
		private ToolStripMenuItem _vpnItem;
		private bool _vpnBusy;
		private bool _exiting;
		private bool _firstShow = true;

		public MainForm()
		{
			InitializeComponent();
			Icon = AppIcon.Icon;
			InitTray();
			BuildUi();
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

		private void BuildUi()
		{
			SuspendLayout();
			foreach (Control c in Controls) c.Dispose();
			Controls.Clear();

			var s = AppSettings.Current;

			var header = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Theme.Accent };
			header.Controls.Add(new PictureBox
			{
				Image = AppIcon.Draw(48), SizeMode = PictureBoxSizeMode.AutoSize,
				Location = new Point(24, 18), BackColor = Color.Transparent
			});
			header.Controls.Add(new Label
			{
				Text = "Spawacz DevTools", ForeColor = Color.White, AutoSize = true,
				Font = new Font("Segoe UI Semibold", 17f), Location = new Point(84, 10), BackColor = Color.Transparent, Tag = "keep"
			});
			header.Controls.Add(new Label
			{
				Text = Localizer.T("Everyday developer toolbox"), ForeColor = Color.FromArgb(220, 235, 250), AutoSize = true,
				Location = new Point(86, 48), BackColor = Color.Transparent, Tag = "keep"
			});

			Controls.Add(SectionLabel(Localizer.T("Tools"), 24, 104));
			AddCard("PowerShell history cleaner", 24, 132, 184, 84, () => OpenTool(new PowerShellCleanerForm()));
			AddCard("Downloader", 228, 132, 184, 84, () => OpenTool(new DownloaderForm()));
			AddCard("Base64 converter", 432, 132, 184, 84, () => OpenTool(new Base64Form()));

			Controls.Add(SectionLabel(Localizer.T("Quick actions"), 24, 234));
			_syncButton = AddCard("Sync time", 24, 262, 188, 64, SyncTime);
			_proxyButton = AddCard("Proxy script", 226, 262, 188, 64, ToggleProxy);
			_vpnButton = AddCard("VPN", 428, 262, 188, 64, ToggleVpn);

			Controls.Add(SectionLabel(Localizer.T("Settings"), 24, 346));
			var panel = new Panel { Location = new Point(24, 374), Size = new Size(592, 150), BackColor = Theme.Surface };
			Controls.Add(panel);

			panel.Controls.Add(new Label { Text = Localizer.T("Language"), AutoSize = true, Location = new Point(16, 20), ForeColor = Theme.Text });
			var lang = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(140, 16), Width = 160 };
			lang.Items.AddRange(new object[] { "Polski", "English" });
			lang.SelectedIndex = s.Language == "pl" ? 0 : 1;
			lang.SelectedIndexChanged += (a, b) =>
			{
				s.Language = lang.SelectedIndex == 0 ? "pl" : "en";
				s.Save();
				RefreshEverything();
			};
			panel.Controls.Add(lang);

			AddCheck(panel, "Dark mode", 16, 56, s.DarkMode, v => { s.DarkMode = v; s.Save(); RefreshEverything(); });
			AddCheck(panel, "Close to tray", 16, 84, s.CloseToTray, v => { s.CloseToTray = v; s.Save(); });
			AddCheck(panel, "Start minimized to tray", 16, 112, s.StartMinimized, v => { s.StartMinimized = v; s.Save(); });

			Controls.Add(header);
			Theme.Apply(this);
			header.BackColor = Theme.Accent;
			panel.BackColor = Theme.Surface;
			foreach (Control c in panel.Controls) if (c is CheckBox) c.BackColor = Theme.Surface;
			UpdateProxyUi();
			UpdateVpnUi();
			ResumeLayout(true);
		}

		private Label SectionLabel(string text, int x, int y) => new Label
		{
			Text = text, AutoSize = true, Location = new Point(x, y),
			Font = new Font("Segoe UI Semibold", 11f), ForeColor = Theme.Text
		};

		private Button AddCard(string englishText, int x, int y, int w, int h, Action onClick)
		{
			var b = new Button
			{
				Text = Localizer.T(englishText), Location = new Point(x, y), Size = new Size(w, h),
				Font = new Font("Segoe UI Semibold", 10.5f), Tag = englishText
			};
			b.Click += (s, e) => onClick();
			Controls.Add(b);
			return b;
		}

		private static void AddCheck(Panel parent, string english, int x, int y, bool value, Action<bool> changed)
		{
			var cb = new CheckBox { Text = Localizer.T(english), AutoSize = true, Location = new Point(x, y), Checked = value };
			cb.CheckedChanged += (s, e) => changed(cb.Checked);
			parent.Controls.Add(cb);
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
				_proxyButton.BackColor = on == true ? Theme.Success : Theme.Accent;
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
				_vpnButton.BackColor = on ? Theme.Success : Theme.Accent;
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
			_tray.Visible = false;
			_tray.Dispose();
			base.OnFormClosing(e);
		}
	}
}
