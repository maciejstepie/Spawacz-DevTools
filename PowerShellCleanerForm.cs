using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
namespace Spawacz_DevTools_Library
{
	/// <summary>
	/// Interaction logic for MainWindow.xaml
	/// </summary>
	public partial class PowerShellCleanerForm : Form
	{
		private string GetPath()
		{

			return @"%userprofile%\AppData\Roaming\Microsoft\Windows\PowerShell\PSReadline\ConsoleHost_history.txt";
		}
		string[] lines = new string[] { };
		public PowerShellCleanerForm()
		{
			InitializeComponent();
			LoadCommandHistory();

		}


		private void LoadCommandHistory()
		{
			string systemPath = Environment.ExpandEnvironmentVariables(GetPath());
			lines = File.ReadAllLines(systemPath);

			HistoryCommandsList.BeginUpdate();
			try
			{
				foreach (string line in lines)
				{
					HistoryCommandsList.Items.Add(line.Trim());
				}
			}
			finally
			{
				HistoryCommandsList.EndUpdate();
			}

		}

		private void RemoveDuplicateButton_Click(object sender, EventArgs e)
		{
			//Double reverse to keep recent ones 
			lines = lines.Reverse().Distinct().Reverse().ToArray();

			HistoryCommandsList.BeginUpdate();
			try
			{
				HistoryCommandsList.Items.Clear();
				foreach (string line in lines)
				{
					HistoryCommandsList.Items.Add(line);
				}
			}
			finally
			{
				HistoryCommandsList.EndUpdate();
			}
		}

		//private void RemoveLineButton_Click(object sender, RoutedEventArgs e)
		//{
		//    HistoryCommandsList.Items.Remove(((Button)sender).DataContext);
		//}

		private void SaveButton_Click(object sender, EventArgs e)
		{

			string systemPath = Environment.ExpandEnvironmentVariables(GetPath());
			File.WriteAllLines(systemPath, lines);
		}

		private void RealodButton_Click(object sender, EventArgs e)
		{
			string systemPath = Environment.ExpandEnvironmentVariables(GetPath());
			lines = File.ReadAllLines(systemPath);

			HistoryCommandsList.BeginUpdate();
			try
			{
				HistoryCommandsList.Items.Clear();
				foreach (string line in lines)
				{
					HistoryCommandsList.Items.Add(line);
				}
			}
			finally
			{
				HistoryCommandsList.EndUpdate();
			}
		}


	}
}
