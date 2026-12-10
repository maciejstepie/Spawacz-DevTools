using System.ComponentModel;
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
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public string FileName
		{
			get => this.NameFileTextBox.Text;
			set => this.NameFileTextBox.Text = value;
		}
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public long RangeEnd { get; internal set; }
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public long RangeStart { get; internal set; }
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public string FileSize
		{
			get => this.SizeTextbox.Text;
			internal set => this.SizeTextbox.Text = value.ToString();
		}

		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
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
