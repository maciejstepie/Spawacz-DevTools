namespace Spawacz_DevTools.Libraries
{
	partial class DownloadRow
	{
		/// <summary> 
		/// Wymagana zmienna projektanta.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary> 
		/// Wyczyść wszystkie używane zasoby.
		/// </summary>
		/// <param name="disposing">prawda, jeżeli zarządzane zasoby powinny zostać zlikwidowane; Fałsz w przeciwnym wypadku.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Kod wygenerowany przez Projektanta składników

		/// <summary> 
		/// Metoda wymagana do obsługi projektanta — nie należy modyfikować 
		/// jej zawartości w edytorze kodu.
		/// </summary>
		private void InitializeComponent()
		{
			this.SizeTextbox = new System.Windows.Forms.TextBox();
			this.NameFileTextBox = new System.Windows.Forms.TextBox();
			this.progressBar = new CustomProgressBar();
			this.SuspendLayout();
			// 
			// SizeTextbox
			// 
			this.SizeTextbox.Enabled = false;
			this.SizeTextbox.Location = new System.Drawing.Point(335, 7);
			this.SizeTextbox.Name = "SizeTextbox";
			this.SizeTextbox.ReadOnly = true;
			this.SizeTextbox.Size = new System.Drawing.Size(149, 20);
			this.SizeTextbox.TabIndex = 3;
			// 
			// NameFileTextBox
			// 
			this.NameFileTextBox.Enabled = false;
			this.NameFileTextBox.Location = new System.Drawing.Point(4, 7);
			this.NameFileTextBox.Name = "NameFileTextBox";
			this.NameFileTextBox.ReadOnly = true;
			this.NameFileTextBox.Size = new System.Drawing.Size(100, 20);
			this.NameFileTextBox.TabIndex = 5;
			// 
			// progressBar
			// 
			this.progressBar.CustomText = null;
			this.progressBar.DisplayStyle = Spawacz_DevTools.Libraries.ProgressBarDisplayText.Percentage;
			this.progressBar.ForeColor = System.Drawing.SystemColors.ScrollBar;
			this.progressBar.Location = new System.Drawing.Point(111, 7);
			this.progressBar.Name = "progressBar";
			this.progressBar.Size = new System.Drawing.Size(218, 23);
			this.progressBar.TabIndex = 6;
			this.progressBar.Type = 0;
			// 
			// DownloadRow
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.AutoSize = true;
			this.Controls.Add(this.progressBar);
			this.Controls.Add(this.NameFileTextBox);
			this.Controls.Add(this.SizeTextbox);
			this.Name = "DownloadRow";
			this.Size = new System.Drawing.Size(489, 35);
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.TextBox SizeTextbox;
		private System.Windows.Forms.TextBox NameFileTextBox;
		private CustomProgressBar progressBar;

	}
}
