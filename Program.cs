using System;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	internal static class Program
	{
		/// <summary>
		/// Główny punkt wejścia dla aplikacji.
		/// </summary>
		[STAThread]
		static void Main()
		{
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);
			SpeechRecognition.ConfigureRuntime(AppSettings.Current.AssistantWhisperCuda);
			Application.Run(new MainForm());
		}
	}
}
