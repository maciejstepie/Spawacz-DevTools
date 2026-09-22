namespace Spawacz_DevTools
{
	partial class DownloaderForm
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

		#region Kod generowany przez Projektanta formularzy systemu Windows

		/// <summary>
		/// Metoda wymagana do obsługi projektanta — nie należy modyfikować
		/// jej zawartości w edytorze kodu.
		/// </summary>
		private void InitializeComponent()
		{
			this.button1 = new System.Windows.Forms.Button();
			this.groupBox1 = new System.Windows.Forms.GroupBox();
			this.groupBox4 = new System.Windows.Forms.GroupBox();
			this.urlTexbox = new System.Windows.Forms.TextBox();
			this.button6 = new System.Windows.Forms.Button();
			this.button5 = new System.Windows.Forms.Button();
			this.button4 = new System.Windows.Forms.Button();
			this.button3 = new System.Windows.Forms.Button();
			this.checkBoxSkip = new System.Windows.Forms.CheckBox();
			this.groupBox3 = new System.Windows.Forms.GroupBox();
			this.parrarelNumberInput = new System.Windows.Forms.NumericUpDown();
			this.groupBox2 = new System.Windows.Forms.GroupBox();
			this.textBox2 = new System.Windows.Forms.TextBox();
			this.label3 = new System.Windows.Forms.Label();
			this.multipleDWRichBox = new System.Windows.Forms.RichTextBox();
			this.RadioButtonDWTypeList = new System.Windows.Forms.RadioButton();
			this.RadioButtonDWTypeSingle = new System.Windows.Forms.RadioButton();
			this.button2 = new System.Windows.Forms.Button();
			this.checkBoxInfTry = new System.Windows.Forms.CheckBox();
			this.logsTextBox = new System.Windows.Forms.RichTextBox();
			this.ProgressBarGroupBox = new System.Windows.Forms.GroupBox();
			this.ProgressBarPanel = new System.Windows.Forms.Panel();
			this.saveFileDialog1 = new System.Windows.Forms.SaveFileDialog();
			this.folderBrowserDialog1 = new System.Windows.Forms.FolderBrowserDialog();
			this.groupBox1.SuspendLayout();
			this.groupBox4.SuspendLayout();
			this.groupBox3.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.parrarelNumberInput)).BeginInit();
			this.groupBox2.SuspendLayout();
			this.ProgressBarGroupBox.SuspendLayout();
			this.SuspendLayout();
			// 
			// button1
			// 
			this.button1.Location = new System.Drawing.Point(6, 19);
			this.button1.Name = "button1";
			this.button1.Size = new System.Drawing.Size(161, 23);
			this.button1.TabIndex = 0;
			this.button1.Text = "Downloader Start";
			this.button1.UseVisualStyleBackColor = true;
			this.button1.Click += new System.EventHandler(this.button1_Click);
			// 
			// groupBox1
			// 
			this.groupBox1.BackColor = System.Drawing.SystemColors.ActiveCaption;
			this.groupBox1.Controls.Add(this.groupBox4);
			this.groupBox1.Controls.Add(this.button6);
			this.groupBox1.Controls.Add(this.button5);
			this.groupBox1.Controls.Add(this.button4);
			this.groupBox1.Controls.Add(this.button3);
			this.groupBox1.Controls.Add(this.checkBoxSkip);
			this.groupBox1.Controls.Add(this.groupBox3);
			this.groupBox1.Controls.Add(this.groupBox2);
			this.groupBox1.Controls.Add(this.label3);
			this.groupBox1.Controls.Add(this.multipleDWRichBox);
			this.groupBox1.Controls.Add(this.RadioButtonDWTypeList);
			this.groupBox1.Controls.Add(this.RadioButtonDWTypeSingle);
			this.groupBox1.Controls.Add(this.button2);
			this.groupBox1.Controls.Add(this.checkBoxInfTry);
			this.groupBox1.Controls.Add(this.logsTextBox);
			this.groupBox1.Controls.Add(this.button1);
			this.groupBox1.Dock = System.Windows.Forms.DockStyle.Left;
			this.groupBox1.Location = new System.Drawing.Point(0, 0);
			this.groupBox1.Name = "groupBox1";
			this.groupBox1.Size = new System.Drawing.Size(419, 553);
			this.groupBox1.TabIndex = 2;
			this.groupBox1.TabStop = false;
			this.groupBox1.Text = "Download Settings";
			// 
			// groupBox4
			// 
			this.groupBox4.Controls.Add(this.urlTexbox);
			this.groupBox4.Location = new System.Drawing.Point(7, 181);
			this.groupBox4.Name = "groupBox4";
			this.groupBox4.Size = new System.Drawing.Size(330, 45);
			this.groupBox4.TabIndex = 24;
			this.groupBox4.TabStop = false;
			this.groupBox4.Text = "Url";
			// 
			// urlTexbox
			// 
			this.urlTexbox.Location = new System.Drawing.Point(3, 19);
			this.urlTexbox.Name = "urlTexbox";
			this.urlTexbox.Size = new System.Drawing.Size(321, 20);
			this.urlTexbox.TabIndex = 3;
			// 
			// button6
			// 
			this.button6.Location = new System.Drawing.Point(211, 19);
			this.button6.Name = "button6";
			this.button6.Size = new System.Drawing.Size(32, 23);
			this.button6.TabIndex = 23;
			this.button6.Text = "button6";
			this.button6.UseVisualStyleBackColor = true;
			// 
			// button5
			// 
			this.button5.Location = new System.Drawing.Point(173, 19);
			this.button5.Name = "button5";
			this.button5.Size = new System.Drawing.Size(32, 23);
			this.button5.TabIndex = 22;
			this.button5.Text = "Pause";
			this.button5.UseVisualStyleBackColor = true;
			// 
			// button4
			// 
			this.button4.Location = new System.Drawing.Point(344, 207);
			this.button4.Name = "button4";
			this.button4.Size = new System.Drawing.Size(47, 23);
			this.button4.TabIndex = 20;
			this.button4.Text = "Paste";
			this.button4.UseVisualStyleBackColor = true;
			// 
			// button3
			// 
			this.button3.Location = new System.Drawing.Point(344, 156);
			this.button3.Name = "button3";
			this.button3.Size = new System.Drawing.Size(47, 23);
			this.button3.TabIndex = 19;
			this.button3.Text = "Paste";
			this.button3.UseVisualStyleBackColor = true;
			// 
			// checkBoxSkip
			// 
			this.checkBoxSkip.AutoSize = true;
			this.checkBoxSkip.Location = new System.Drawing.Point(106, 63);
			this.checkBoxSkip.Name = "checkBoxSkip";
			this.checkBoxSkip.Size = new System.Drawing.Size(99, 17);
			this.checkBoxSkip.TabIndex = 18;
			this.checkBoxSkip.Text = "Skip on Existed";
			this.checkBoxSkip.UseVisualStyleBackColor = true;
			// 
			// groupBox3
			// 
			this.groupBox3.Controls.Add(this.parrarelNumberInput);
			this.groupBox3.Location = new System.Drawing.Point(288, 48);
			this.groupBox3.Name = "groupBox3";
			this.groupBox3.Size = new System.Drawing.Size(103, 41);
			this.groupBox3.TabIndex = 17;
			this.groupBox3.TabStop = false;
			this.groupBox3.Text = "Pararell Chunks";
			// 
			// parrarelNumberInput
			// 
			this.parrarelNumberInput.Location = new System.Drawing.Point(6, 15);
			this.parrarelNumberInput.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
			this.parrarelNumberInput.Name = "parrarelNumberInput";
			this.parrarelNumberInput.Size = new System.Drawing.Size(85, 20);
			this.parrarelNumberInput.TabIndex = 6;
			this.parrarelNumberInput.Value = new decimal(new int[] {
            4,
            0,
            0,
            0});
			// 
			// groupBox2
			// 
			this.groupBox2.Controls.Add(this.textBox2);
			this.groupBox2.Location = new System.Drawing.Point(6, 134);
			this.groupBox2.Name = "groupBox2";
			this.groupBox2.Size = new System.Drawing.Size(331, 41);
			this.groupBox2.TabIndex = 16;
			this.groupBox2.TabStop = false;
			this.groupBox2.Text = "Filename";
			// 
			// textBox2
			// 
			this.textBox2.Location = new System.Drawing.Point(6, 12);
			this.textBox2.Name = "textBox2";
			this.textBox2.Size = new System.Drawing.Size(319, 20);
			this.textBox2.TabIndex = 5;
			// 
			// label3
			// 
			this.label3.AutoSize = true;
			this.label3.Location = new System.Drawing.Point(7, 369);
			this.label3.Name = "label3";
			this.label3.Size = new System.Drawing.Size(30, 13);
			this.label3.TabIndex = 15;
			this.label3.Text = "Logs";
			// 
			// multipleDWRichBox
			// 
			this.multipleDWRichBox.Enabled = false;
			this.multipleDWRichBox.Location = new System.Drawing.Point(6, 255);
			this.multipleDWRichBox.Name = "multipleDWRichBox";
			this.multipleDWRichBox.Size = new System.Drawing.Size(385, 111);
			this.multipleDWRichBox.TabIndex = 14;
			this.multipleDWRichBox.Text = "";
			// 
			// RadioButtonDWTypeList
			// 
			this.RadioButtonDWTypeList.AutoSize = true;
			this.RadioButtonDWTypeList.Location = new System.Drawing.Point(7, 232);
			this.RadioButtonDWTypeList.Name = "RadioButtonDWTypeList";
			this.RadioButtonDWTypeList.Size = new System.Drawing.Size(41, 17);
			this.RadioButtonDWTypeList.TabIndex = 12;
			this.RadioButtonDWTypeList.Text = "List";
			this.RadioButtonDWTypeList.UseVisualStyleBackColor = true;
			this.RadioButtonDWTypeList.CheckedChanged += new System.EventHandler(this.RadioButtonDWTypeList_CheckedChanged);
			// 
			// RadioButtonDWTypeSingle
			// 
			this.RadioButtonDWTypeSingle.AutoSize = true;
			this.RadioButtonDWTypeSingle.Checked = true;
			this.RadioButtonDWTypeSingle.Location = new System.Drawing.Point(6, 86);
			this.RadioButtonDWTypeSingle.Name = "RadioButtonDWTypeSingle";
			this.RadioButtonDWTypeSingle.Size = new System.Drawing.Size(70, 17);
			this.RadioButtonDWTypeSingle.TabIndex = 11;
			this.RadioButtonDWTypeSingle.TabStop = true;
			this.RadioButtonDWTypeSingle.Text = "Single file";
			this.RadioButtonDWTypeSingle.UseVisualStyleBackColor = true;
			this.RadioButtonDWTypeSingle.CheckedChanged += new System.EventHandler(this.RadioButtonDWTypeSingle_CheckedChanged);
			// 
			// button2
			// 
			this.button2.Location = new System.Drawing.Point(257, 19);
			this.button2.Name = "button2";
			this.button2.Size = new System.Drawing.Size(134, 23);
			this.button2.TabIndex = 10;
			this.button2.Text = "Destination open";
			this.button2.UseVisualStyleBackColor = true;
			this.button2.Click += new System.EventHandler(this.button2_Click);
			// 
			// checkBoxInfTry
			// 
			this.checkBoxInfTry.AutoSize = true;
			this.checkBoxInfTry.Checked = true;
			this.checkBoxInfTry.CheckState = System.Windows.Forms.CheckState.Checked;
			this.checkBoxInfTry.Location = new System.Drawing.Point(6, 63);
			this.checkBoxInfTry.Name = "checkBoxInfTry";
			this.checkBoxInfTry.Size = new System.Drawing.Size(94, 17);
			this.checkBoxInfTry.TabIndex = 9;
			this.checkBoxInfTry.Text = "Try Until Done";
			this.checkBoxInfTry.UseVisualStyleBackColor = true;
			// 
			// logsTextBox
			// 
			this.logsTextBox.Location = new System.Drawing.Point(6, 385);
			this.logsTextBox.Name = "logsTextBox";
			this.logsTextBox.Size = new System.Drawing.Size(385, 144);
			this.logsTextBox.TabIndex = 2;
			this.logsTextBox.Text = "";
			this.logsTextBox.TextChanged += new System.EventHandler(this.LogsTextBox_TextChanged);
			// 
			// ProgressBarGroupBox
			// 
			this.ProgressBarGroupBox.AutoSize = true;
			this.ProgressBarGroupBox.BackColor = System.Drawing.SystemColors.ActiveCaption;
			this.ProgressBarGroupBox.Controls.Add(this.ProgressBarPanel);
			this.ProgressBarGroupBox.Dock = System.Windows.Forms.DockStyle.Right;
			this.ProgressBarGroupBox.Location = new System.Drawing.Point(425, 0);
			this.ProgressBarGroupBox.Name = "ProgressBarGroupBox";
			this.ProgressBarGroupBox.Size = new System.Drawing.Size(504, 553);
			this.ProgressBarGroupBox.TabIndex = 7;
			this.ProgressBarGroupBox.TabStop = false;
			this.ProgressBarGroupBox.Text = "Download Progress";
			// 
			// ProgressBarPanel
			// 
			this.ProgressBarPanel.AutoScroll = true;
			this.ProgressBarPanel.AutoScrollMinSize = new System.Drawing.Size(250, 250);
			this.ProgressBarPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
			this.ProgressBarPanel.BackColor = System.Drawing.SystemColors.AppWorkspace;
			this.ProgressBarPanel.Dock = System.Windows.Forms.DockStyle.Right;
			this.ProgressBarPanel.Location = new System.Drawing.Point(3, 16);
			this.ProgressBarPanel.Name = "ProgressBarPanel";
			this.ProgressBarPanel.Size = new System.Drawing.Size(498, 534);
			this.ProgressBarPanel.TabIndex = 0;
			this.ProgressBarPanel.ControlAdded += new System.Windows.Forms.ControlEventHandler(this.ProgressBarPanel_ControlAdded);
			// 
			// DownloaderForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(929, 553);
			this.Controls.Add(this.groupBox1);
			this.Controls.Add(this.ProgressBarGroupBox);
			this.Name = "DownloaderForm";
			this.Text = "Downloader";
			this.groupBox1.ResumeLayout(false);
			this.groupBox1.PerformLayout();
			this.groupBox4.ResumeLayout(false);
			this.groupBox4.PerformLayout();
			this.groupBox3.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.parrarelNumberInput)).EndInit();
			this.groupBox2.ResumeLayout(false);
			this.groupBox2.PerformLayout();
			this.ProgressBarGroupBox.ResumeLayout(false);
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.Button button1;
		private System.Windows.Forms.GroupBox groupBox1;
		private System.Windows.Forms.RichTextBox logsTextBox;
		private System.Windows.Forms.TextBox urlTexbox;
		private System.Windows.Forms.SaveFileDialog saveFileDialog1;
		private System.Windows.Forms.NumericUpDown parrarelNumberInput;
		private System.Windows.Forms.TextBox textBox2;
		private System.Windows.Forms.GroupBox ProgressBarGroupBox;
		private System.Windows.Forms.CheckBox checkBoxInfTry;
		private System.Windows.Forms.Button button2;
		private System.Windows.Forms.RichTextBox multipleDWRichBox;
		private System.Windows.Forms.RadioButton RadioButtonDWTypeList;
		private System.Windows.Forms.RadioButton RadioButtonDWTypeSingle;
		private System.Windows.Forms.Label label3;
		private System.Windows.Forms.FolderBrowserDialog folderBrowserDialog1;
		private System.Windows.Forms.GroupBox groupBox2;
		private System.Windows.Forms.Panel ProgressBarPanel;
		private System.Windows.Forms.GroupBox groupBox3;
		private System.Windows.Forms.CheckBox checkBoxSkip;
		private System.Windows.Forms.Button button4;
		private System.Windows.Forms.Button button3;
		private System.Windows.Forms.Button button6;
		private System.Windows.Forms.Button button5;
		private System.Windows.Forms.GroupBox groupBox4;
	}
}

