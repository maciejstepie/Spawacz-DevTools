using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	internal sealed class AssistantLogsForm : Form
	{
		private readonly AssistantServer _assistant;
		private readonly RichTextBox _node = LogTextBox();
		private readonly RichTextBox _backend = LogTextBox();
		private readonly RichTextBox _ollama = LogTextBox();
		private readonly Button[] _sourceButtons = new Button[3];
		private readonly Label _sourceTitle = new Label();
		private readonly Label _sourceDescription = new Label();
		private readonly Timer _timer = new Timer { Interval = 2000 };
		private readonly string _ollamaPath = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Ollama", "server.log");

		public AssistantLogsForm(AssistantServer assistant)
		{
			_assistant = assistant;
			Text = Localizer.T("Assistant logs");
			ClientSize = new Size(800, 540);
			MinimumSize = new Size(520, 390);
			StartPosition = FormStartPosition.CenterParent;

			var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 16), ColumnCount = 1, RowCount = 5 };
			layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
			layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
			Controls.Add(layout);

			var header = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
			var title = new Label { Text = Localizer.T("Assistant logs"), AutoSize = true, Location = new Point(0, 0), Font = new Font("Segoe UI Semibold", 16f), Tag = "keep" };
			var subtitle = new Label { Text = Localizer.T("Monitor your local assistant services"), AutoSize = true, Location = new Point(2, 39), Tag = "keep" };
			header.Controls.AddRange(new Control[] { title, subtitle });
			layout.Controls.Add(header, 0, 0);

			var navigation = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false };
			string[] names = { "Node", "Backend", "Ollama" };
			for (int i = 0; i < names.Length; i++)
			{
				int source = i;
				var button = new Button { Text = names[i], Size = new Size(110, 36), Margin = new Padding(0, 0, 8, 0), Font = new Font("Segoe UI Semibold", 9.5f) };
				button.Click += (sender, args) => SelectSource(source);
				_sourceButtons[i] = button;
				navigation.Controls.Add(button);
			}
			layout.Controls.Add(navigation, 0, 1);

			var sourceHeader = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
			_sourceTitle.AutoSize = true;
			_sourceTitle.Location = new Point(0, 3);
			_sourceTitle.Font = new Font("Segoe UI Semibold", 11f);
			_sourceTitle.Tag = "keep";
			_sourceDescription.Dock = DockStyle.Bottom;
			_sourceDescription.Height = 24;
			_sourceDescription.AutoEllipsis = true;
			_sourceDescription.Tag = "keep";
			sourceHeader.Controls.AddRange(new Control[] { _sourceTitle, _sourceDescription });
			layout.Controls.Add(sourceHeader, 0, 2);

			var frame = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), Margin = Padding.Empty };
			var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
			content.Controls.AddRange(new Control[] { _node, _backend, _ollama });
			frame.Controls.Add(content);
			layout.Controls.Add(frame, 0, 3);

			var footer = new Label { Text = Localizer.T("Updates every 2 seconds"), Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft, Tag = "keep" };
			layout.Controls.Add(footer, 0, 4);

			Theme.Apply(this);
			Color back = Theme.Dark ? Color.FromArgb(25, 34, 31) : Color.FromArgb(243, 245, 240);
			Color surface = Theme.Dark ? Color.FromArgb(36, 48, 43) : Color.White;
			Color text = Theme.Dark ? Color.FromArgb(231, 238, 233) : Color.FromArgb(36, 45, 42);
			Color muted = Theme.Dark ? Color.FromArgb(169, 187, 176) : Color.FromArgb(100, 116, 106);
			Color border = Theme.Dark ? Color.FromArgb(62, 79, 70) : Color.FromArgb(219, 228, 221);
			BackColor = back;
			layout.BackColor = header.BackColor = navigation.BackColor = sourceHeader.BackColor = back;
			title.ForeColor = _sourceTitle.ForeColor = text;
			subtitle.ForeColor = _sourceDescription.ForeColor = footer.ForeColor = muted;
			frame.BackColor = border;
			content.BackColor = surface;
			foreach (RichTextBox box in new[] { _node, _backend, _ollama })
			{
				box.BackColor = surface;
				box.ForeColor = text;
				box.BorderStyle = BorderStyle.None;
			}
			SelectSource(0);
			_timer.Tick += (sender, args) => RefreshLogs();
			_timer.Start();
			RefreshLogs();
		}

		private static RichTextBox LogTextBox() => new RichTextBox
		{
			Dock = DockStyle.Fill, Multiline = true, ReadOnly = true,
			ScrollBars = RichTextBoxScrollBars.Both, WordWrap = false,
			DetectUrls = false, Font = new Font("Consolas", 9.5f)
		};

		private void SelectSource(int selected)
		{
			string[] descriptions =
			{
				Localizer.T("Node output from this DevTools session."),
				Localizer.T("Backend output from this DevTools session."),
				Localizer.T("Ollama log file") + ": " + _ollamaPath
			};
			RichTextBox[] boxes = { _node, _backend, _ollama };
			for (int i = 0; i < _sourceButtons.Length; i++)
			{
				bool active = i == selected;
				Button button = _sourceButtons[i];
				button.FlatStyle = FlatStyle.Flat;
				button.FlatAppearance.BorderSize = 1;
				button.FlatAppearance.BorderColor = active ? Color.FromArgb(4, 120, 87) :
					Theme.Dark ? Color.FromArgb(62, 79, 70) : Color.FromArgb(219, 228, 221);
				button.BackColor = active ? Color.FromArgb(4, 120, 87) :
					Theme.Dark ? Color.FromArgb(36, 48, 43) : Color.White;
				button.ForeColor = active ? Color.White :
					Theme.Dark ? Color.FromArgb(231, 238, 233) : Color.FromArgb(36, 45, 42);
				button.FlatAppearance.MouseOverBackColor = active ? Color.FromArgb(5, 150, 105) :
					Theme.Dark ? Color.FromArgb(54, 74, 63) : Color.FromArgb(235, 244, 237);
				button.FlatAppearance.MouseDownBackColor = active ? Color.FromArgb(6, 95, 70) : button.FlatAppearance.BorderColor;
				button.UseVisualStyleBackColor = false;
				button.Cursor = Cursors.Hand;
				boxes[i].Visible = active;
			}
			_sourceTitle.Text = _sourceButtons[selected].Text;
			_sourceDescription.Text = descriptions[selected];
		}

		private void RefreshLogs()
		{
			SetText(_node, _assistant.FrontendLogs, Localizer.T("No Node output yet."));
			SetText(_backend, _assistant.BackendLogs, Localizer.T("No backend output yet."));
			try
			{
				using var stream = new FileStream(_ollamaPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
				bool truncated = stream.Length > 64000;
				if (truncated) stream.Seek(-64000, SeekOrigin.End);
				using var reader = new StreamReader(stream, Encoding.UTF8, true);
				if (truncated) reader.ReadLine();
				SetText(_ollama, reader.ReadToEnd(), Localizer.T("The Ollama log file is empty."));
			}
			catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
			{
				SetText(_ollama, "", Localizer.T("Ollama log file not found. Ollama may use another log location."));
			}
			catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
			{
				SetText(_ollama, "", Localizer.T("Could not read the Ollama log file:") + " " + ex.Message);
			}
		}

		private static void SetText(RichTextBox box, string text, string emptyMessage)
		{
			if (string.IsNullOrEmpty(text)) text = emptyMessage;
			if (string.Equals(box.Tag as string, text, StringComparison.Ordinal)) return;
			bool atEnd = box.SelectionStart + box.SelectionLength == box.TextLength;
			int selection = box.SelectionStart;
			int selectionLength = box.SelectionLength;
			box.Text = text;
			box.Tag = text;
			box.SelectionStart = atEnd ? box.TextLength : Math.Min(selection, box.TextLength);
			if (!atEnd) box.SelectionLength = Math.Min(selectionLength, box.TextLength - box.SelectionStart);
			if (atEnd) box.ScrollToCaret();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing) _timer.Dispose();
			base.Dispose(disposing);
		}
	}
}
