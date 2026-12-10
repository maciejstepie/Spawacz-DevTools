using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Spawacz_DevTools.Libraries
{
	public enum ProgressBarDisplayText
	{
		Percentage,
		CustomText
	}

	class CustomProgressBar : ProgressBar
	{
		//Property to set to decide whether to print a % or Text
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public ProgressBarDisplayText DisplayStyle { get; set; }

		//Property to hold the custom text
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public string CustomText { get; set; }
		[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
		public int Type { get; set; }

		private CustomProgressBar()
		{
			// Modify the ControlStyles flags
			//http://msdn.microsoft.com/en-us/library/system.windows.forms.controlstyles.aspx
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
		}
		public CustomProgressBar(int maximum = 1000)
		{
			// Modify the ControlStyles flags
			//http://msdn.microsoft.com/en-us/library/system.windows.forms.controlstyles.aspx
			SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
			this.Maximum = maximum;
		}
		protected override void OnPaint(PaintEventArgs e)
		{
			Rectangle rect = ClientRectangle;
			Graphics g = e.Graphics;


			ProgressBarRenderer.DrawHorizontalBar(g, rect);
			rect.Inflate(-3, -3);
			if (Value > 0)
			{
				// As we doing this ourselves we need to draw the chunks on the progress bar
				//to odpowiada za rysowanie paska kolorowego


				Rectangle clip = new Rectangle(rect.X, rect.Y, (int)Math.Round(((float)Value / Maximum) * rect.Width), rect.Height);
				//ProgressBarRenderer.DrawHorizontalChunks(g, clip);

				Brush brush = new SolidBrush(Type == 1 ? Color.Chartreuse : Color.Red);
				e.Graphics.FillRectangle(brush, clip);
			}

			// Set the Display text (Either a % amount or our custom text
			float percent = (float)(((double)this.Value / (double)this.Maximum) * 100);
			string text = DisplayStyle == ProgressBarDisplayText.Percentage ? percent.ToString() + '%' : CustomText;

			using (Font f = new Font(FontFamily.GenericSerif, 10))
			{

				SizeF len = g.MeasureString(text, f);
				// Calculate the location of the text (the middle of progress bar)
				// Point location = new Point(Convert.ToInt32((rect.Width / 2) - (len.Width / 2)), Convert.ToInt32((rect.Height / 2) - (len.Height / 2)));
				Point location = new Point(Convert.ToInt32((Width / 2) - len.Width / 2), Convert.ToInt32((Height / 2) - len.Height / 2));
				// The commented-out code will centre the text into the highlighted area only. This will centre the text regardless of the highlighted area.
				// Draw the custom text
				g.DrawString(text, f, Brushes.Black, location);
			}
		}
	}
}



