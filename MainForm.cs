using Spawacz_DevTools_Library;
using System;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	public partial class MainForm : Form
	{
		public MainForm()
		{
			InitializeComponent();
		}

		private void PowerShellButton_Click(object sender, EventArgs e)
		{
			PowerShellCleanerForm pscForm = new PowerShellCleanerForm();
			pscForm.Show();
		}

		private void DownloaderButton_Click(object sender, EventArgs e)
		{
			DownloaderForm dwForm = new DownloaderForm();
			dwForm.Show();
		}

		private void button1_Click(object sender, EventArgs e)
		{
			Base64Form b64fornm = new Base64Form();
			b64fornm.Show();
		}
	}
}
