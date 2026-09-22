using Spawacz_DevTools_Library;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	public partial class DownloaderForm : Form
	{
		public DownloaderForm()
		{
			InitializeComponent();
			Init();
		}

		private void Init()
		{
			ProgressBarPanel.HorizontalScroll.Enabled = false;
			ProgressBarPanel.VerticalScroll.Enabled = false;
			ProgressBarPanel.HorizontalScroll.Visible = false;
			ProgressBarPanel.HorizontalScroll.Maximum = 0;
		}

		private void button1_Click(object sender, EventArgs e)
		{
			List<string> listUrls = PrepareUrls();

			DownloaderOptions options = new DownloaderOptions((int)parrarelNumberInput.Value, logsTextBox, ProgressBarPanel, checkBoxInfTry.Checked, checkBoxSkip.Checked);
			Downloader dw = new Downloader(options);
			Task.Run(() =>
			dw.Download(listUrls, AppDomain.CurrentDomain.BaseDirectory, RadioButtonDWTypeSingle.Checked ? textBox2.Text : null));
		}

		private List<string> PrepareUrls()
		{
			if (RadioButtonDWTypeSingle.Checked)
			{
				return new List<string> { urlTexbox.Text };
			}
			else
			{
				return multipleDWRichBox.Lines.ToList();
			}
		}

		private void LogsTextBox_TextChanged(object sender, EventArgs e)
		{
			logsTextBox.SelectionStart = logsTextBox.TextLength;
			logsTextBox.ScrollToCaret();
		}

		private void button2_Click(object sender, EventArgs e)
		{
			Process.Start("explorer.exe", AppDomain.CurrentDomain.BaseDirectory);
		}

		private void RadioButtonDWTypeList_CheckedChanged(object sender, EventArgs e)
		{
			if (RadioButtonDWTypeList.Checked)
			{
				multipleDWRichBox.Enabled = true;
			}
		}

		private void RadioButtonDWTypeSingle_CheckedChanged(object sender, EventArgs e)
		{
			if (RadioButtonDWTypeSingle.Checked)
			{
				multipleDWRichBox.Enabled = false;
			}
		}

		private void ProgressBarPanel_ControlAdded(object sender, ControlEventArgs e)
		{
			ProgressBarPanel.ScrollControlIntoView(e.Control);
		}
	}
	public struct DownloaderOptions
	{
		public int NumberOfParallelDownloads;
		public RichTextBox logsTextBox;
		public Panel progressBarPanel;
		public bool TryUntilDone;
		public bool skipExisted;

		public DownloaderOptions(int NumberOfParallelDownloads, RichTextBox logsTextBox, Panel progressBarPanel, bool TryUntilDone, bool skipExisted)
		{
			this.NumberOfParallelDownloads = NumberOfParallelDownloads;
			this.logsTextBox = logsTextBox;
			this.progressBarPanel = progressBarPanel;
			this.TryUntilDone = TryUntilDone;
			this.skipExisted = skipExisted;
		}


	}
}
