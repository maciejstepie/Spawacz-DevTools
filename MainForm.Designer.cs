
namespace Spawacz_DevTools
{
	partial class MainForm
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null))
			{
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows Form Designer generated code

		/// <summary>
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
			this.PowerShellButton = new System.Windows.Forms.Button();
			this.DownloaderButton = new System.Windows.Forms.Button();
			this.button1 = new System.Windows.Forms.Button();
			this.SuspendLayout();
			// 
			// PowerShellButton
			// 
			this.PowerShellButton.Location = new System.Drawing.Point(12, 12);
			this.PowerShellButton.Name = "PowerShellButton";
			this.PowerShellButton.Size = new System.Drawing.Size(131, 23);
			this.PowerShellButton.TabIndex = 0;
			this.PowerShellButton.Text = "PowerShellCleaner";
			this.PowerShellButton.UseVisualStyleBackColor = true;
			this.PowerShellButton.Click += new System.EventHandler(this.PowerShellButton_Click);
			// 
			// DownloaderButton
			// 
			this.DownloaderButton.Location = new System.Drawing.Point(13, 42);
			this.DownloaderButton.Name = "DownloaderButton";
			this.DownloaderButton.Size = new System.Drawing.Size(130, 23);
			this.DownloaderButton.TabIndex = 1;
			this.DownloaderButton.Text = "Downloader";
			this.DownloaderButton.UseVisualStyleBackColor = true;
			this.DownloaderButton.Click += new System.EventHandler(this.DownloaderButton_Click);
			// 
			// button1
			// 
			this.button1.Location = new System.Drawing.Point(13, 72);
			this.button1.Name = "button1";
			this.button1.Size = new System.Drawing.Size(130, 23);
			this.button1.TabIndex = 2;
			this.button1.Text = "Base64 Converter";
			this.button1.UseVisualStyleBackColor = true;
			this.button1.Click += new System.EventHandler(this.button1_Click);
			// 
			// MainForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(800, 450);
			this.Controls.Add(this.button1);
			this.Controls.Add(this.DownloaderButton);
			this.Controls.Add(this.PowerShellButton);
			this.Name = "MainForm";
			this.Text = "MainForm";
			this.ResumeLayout(false);

		}

		#endregion

		private System.Windows.Forms.Button PowerShellButton;
		private System.Windows.Forms.Button DownloaderButton;
		private System.Windows.Forms.Button button1;
	}
}