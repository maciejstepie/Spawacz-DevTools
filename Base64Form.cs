using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	public partial class Base64Form : Form
	{

		public Base64Form()
		{
			InitializeComponent();

			string test = "";
			RichTextBoxInput.Text = test;
		}

		private void Button1_Click(object sender, EventArgs e)
		{
			string tmp = RichTextBoxInput.Text;
			byte[] data = Convert.FromBase64String(tmp);
			tmp = Encoding.UTF8.GetString(data);
			richTextBoxOutput.Text = tmp;
		}

		private void SwitchTextButton_Click(object sender, EventArgs e)
		{
			string tmp = richTextBoxOutput.Text;
			richTextBoxOutput.Text = RichTextBoxInput.Text;
			RichTextBoxInput.Text = tmp;
		}

		private void ConvertToBase64Button_Click(object sender, EventArgs e)
		{
			string tmp = RichTextBoxInput.Text;
			byte[] data = Encoding.UTF8.GetBytes(tmp);			
			tmp = Convert.ToBase64String(data);
			richTextBoxOutput.Text = tmp;
		}
	}
}
