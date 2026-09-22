using System.Windows.Forms;

namespace Spawacz_DevTools.Libraries
{
	public partial class DownloadRow : UserControl
	{
		public DownloadRow()
		{

			this.progressBar = new CustomProgressBar();
			InitializeComponent();

		}
		public string FileName
		{
			get => this.NameFileTextBox.Text;
			set => this.NameFileTextBox.Text = value;
		}
		public long RangeEnd { get; internal set; }
		public long RangeStart { get; internal set; }
		public string FileSize
		{
			get => this.SizeTextbox.Text;
			internal set => this.SizeTextbox.Text = value.ToString();
		}

		public string Uuid { get; internal set; }
		internal void UpdateProgressBarColor(int type)
		{
			if (InvokeRequired)
			{
				_ = this.Invoke((MethodInvoker)delegate ()
				{
					progressBar.Type = type;
				});
			}
			else
			{
				progressBar.Type = type;
			}

		}
		internal void UpdateProgressBar(int procentage, int type)
		{
			if (InvokeRequired)
			{
				this.Invoke((MethodInvoker)delegate ()
				{
					progressBar.Value = procentage;
					progressBar.Type = type;
				});
			}
			else
			{
				progressBar.Value = procentage;
				progressBar.Type = type;
			}

		}
		


	}
}
