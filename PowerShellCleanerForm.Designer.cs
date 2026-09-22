namespace Spawacz_DevTools_Library
{
	partial class PowerShellCleanerForm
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
			this.SaveButton = new System.Windows.Forms.Button();
			this.RemoveDuplicateButton = new System.Windows.Forms.Button();
			this.HistoryCommandsList = new System.Windows.Forms.ListView();
			this.columnHeader1 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.columnHeader2 = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
			this.button1 = new System.Windows.Forms.Button();
			this.SuspendLayout();
			// 
			// SaveButton
			// 
			this.SaveButton.Location = new System.Drawing.Point(672, 34);
			this.SaveButton.Name = "SaveButton";
			this.SaveButton.Size = new System.Drawing.Size(75, 23);
			this.SaveButton.TabIndex = 1;
			this.SaveButton.Text = "Save";
			this.SaveButton.UseVisualStyleBackColor = true;
			this.SaveButton.Click += new System.EventHandler(this.SaveButton_Click);
			// 
			// RemoveDuplicateButton
			// 
			this.RemoveDuplicateButton.Location = new System.Drawing.Point(672, 77);
			this.RemoveDuplicateButton.Name = "RemoveDuplicateButton";
			this.RemoveDuplicateButton.Size = new System.Drawing.Size(75, 23);
			this.RemoveDuplicateButton.TabIndex = 2;
			this.RemoveDuplicateButton.Text = "Remove Duplicates";
			this.RemoveDuplicateButton.UseVisualStyleBackColor = true;
			this.RemoveDuplicateButton.Click += new System.EventHandler(this.RemoveDuplicateButton_Click);
			// 
			// HistoryCommandsList
			// 
			this.HistoryCommandsList.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.columnHeader1,
            this.columnHeader2});
			this.HistoryCommandsList.FullRowSelect = true;
			this.HistoryCommandsList.GridLines = true;
			this.HistoryCommandsList.HideSelection = false;
			this.HistoryCommandsList.Location = new System.Drawing.Point(12, 12);
			this.HistoryCommandsList.Name = "HistoryCommandsList";
			this.HistoryCommandsList.Size = new System.Drawing.Size(654, 426);
			this.HistoryCommandsList.TabIndex = 3;
			this.HistoryCommandsList.UseCompatibleStateImageBehavior = false;
			this.HistoryCommandsList.View = System.Windows.Forms.View.Details;
			// 
			// columnHeader1
			// 
			this.columnHeader1.Text = "Command";
			this.columnHeader1.Width = 553;
			// 
			// columnHeader2
			// 
			this.columnHeader2.Text = "Delete";
			this.columnHeader2.Width = 87;
			// 
			// button1
			// 
			this.button1.Location = new System.Drawing.Point(672, 107);
			this.button1.Name = "button1";
			this.button1.Size = new System.Drawing.Size(75, 23);
			this.button1.TabIndex = 6;
			this.button1.Text = "Reload file";
			this.button1.UseVisualStyleBackColor = true;
			this.button1.Click += new System.EventHandler(this.RealodButton_Click);
			// 
			// PowerShellCleanerForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(800, 450);
			this.Controls.Add(this.button1);
			this.Controls.Add(this.HistoryCommandsList);
			this.Controls.Add(this.RemoveDuplicateButton);
			this.Controls.Add(this.SaveButton);
			this.Name = "PowerShellCleanerForm";
			this.Text = "Console Cleaner";
			this.ResumeLayout(false);

		}

		#endregion
		private System.Windows.Forms.Button SaveButton;
		private System.Windows.Forms.Button RemoveDuplicateButton;
		private System.Windows.Forms.ListView HistoryCommandsList;
		private System.Windows.Forms.ColumnHeader columnHeader1;
		private System.Windows.Forms.ColumnHeader columnHeader2;
		private System.Windows.Forms.Button button1;
	}
}