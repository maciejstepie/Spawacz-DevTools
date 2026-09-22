namespace Spawacz_DevTools
{
	partial class Base64Form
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
			this.button1 = new System.Windows.Forms.Button();
			this.panel1 = new System.Windows.Forms.Panel();
			this.groupBox2 = new System.Windows.Forms.GroupBox();
			this.richTextBoxOutput = new System.Windows.Forms.RichTextBox();
			this.groupBox1 = new System.Windows.Forms.GroupBox();
			this.RichTextBoxInput = new System.Windows.Forms.RichTextBox();
			this.ConvertToBase64Button = new System.Windows.Forms.Button();
			this.SwitchTextButton = new System.Windows.Forms.Button();
			this.CopyInputButton = new System.Windows.Forms.Button();
			this.CopyOutputButton = new System.Windows.Forms.Button();
			this.panel1.SuspendLayout();
			this.groupBox2.SuspendLayout();
			this.groupBox1.SuspendLayout();
			this.SuspendLayout();
			// 
			// button1
			// 
			this.button1.Location = new System.Drawing.Point(13, 11);
			this.button1.Name = "button1";
			this.button1.Size = new System.Drawing.Size(122, 23);
			this.button1.TabIndex = 0;
			this.button1.Text = "Convert to string";
			this.button1.UseVisualStyleBackColor = true;
			this.button1.Click += new System.EventHandler(this.Button1_Click);
			// 
			// panel1
			// 
			this.panel1.Controls.Add(this.groupBox2);
			this.panel1.Controls.Add(this.groupBox1);
			this.panel1.Location = new System.Drawing.Point(13, 40);
			this.panel1.Name = "panel1";
			this.panel1.Size = new System.Drawing.Size(775, 398);
			this.panel1.TabIndex = 1;
			// 
			// groupBox2
			// 
			this.groupBox2.Controls.Add(this.richTextBoxOutput);
			this.groupBox2.Location = new System.Drawing.Point(388, 4);
			this.groupBox2.Name = "groupBox2";
			this.groupBox2.Size = new System.Drawing.Size(384, 391);
			this.groupBox2.TabIndex = 2;
			this.groupBox2.TabStop = false;
			this.groupBox2.Text = "Output";
			// 
			// richTextBoxOutput
			// 
			this.richTextBoxOutput.Location = new System.Drawing.Point(6, 19);
			this.richTextBoxOutput.Name = "richTextBoxOutput";
			this.richTextBoxOutput.Size = new System.Drawing.Size(366, 366);
			this.richTextBoxOutput.TabIndex = 0;
			this.richTextBoxOutput.Text = "";
			// 
			// groupBox1
			// 
			this.groupBox1.Controls.Add(this.RichTextBoxInput);
			this.groupBox1.Location = new System.Drawing.Point(4, 4);
			this.groupBox1.Name = "groupBox1";
			this.groupBox1.Size = new System.Drawing.Size(378, 391);
			this.groupBox1.TabIndex = 1;
			this.groupBox1.TabStop = false;
			this.groupBox1.Text = "Input";
			// 
			// RichTextBoxInput
			// 
			this.RichTextBoxInput.Location = new System.Drawing.Point(6, 19);
			this.RichTextBoxInput.Name = "RichTextBoxInput";
			this.RichTextBoxInput.Size = new System.Drawing.Size(372, 366);
			this.RichTextBoxInput.TabIndex = 0;
			this.RichTextBoxInput.Text = "";
			// 
			// ConvertToBase64Button
			// 
			this.ConvertToBase64Button.Location = new System.Drawing.Point(142, 11);
			this.ConvertToBase64Button.Name = "ConvertToBase64Button";
			this.ConvertToBase64Button.Size = new System.Drawing.Size(110, 23);
			this.ConvertToBase64Button.TabIndex = 2;
			this.ConvertToBase64Button.Text = "Convert to Base64";
			this.ConvertToBase64Button.UseVisualStyleBackColor = true;
			this.ConvertToBase64Button.Click += new System.EventHandler(this.ConvertToBase64Button_Click);
			// 
			// SwitchTextButton
			// 
			this.SwitchTextButton.Location = new System.Drawing.Point(259, 11);
			this.SwitchTextButton.Name = "SwitchTextButton";
			this.SwitchTextButton.Size = new System.Drawing.Size(75, 23);
			this.SwitchTextButton.TabIndex = 3;
			this.SwitchTextButton.Text = "Switch Text";
			this.SwitchTextButton.UseVisualStyleBackColor = true;
			this.SwitchTextButton.Click += new System.EventHandler(this.SwitchTextButton_Click);
			// 
			// CopyInputButton
			// 
			this.CopyInputButton.Location = new System.Drawing.Point(407, 11);
			this.CopyInputButton.Name = "CopyInputButton";
			this.CopyInputButton.Size = new System.Drawing.Size(75, 23);
			this.CopyInputButton.TabIndex = 4;
			this.CopyInputButton.Text = "Copy Input";
			this.CopyInputButton.UseVisualStyleBackColor = true;
			// 
			// CopyOutputButton
			// 
			this.CopyOutputButton.Location = new System.Drawing.Point(488, 11);
			this.CopyOutputButton.Name = "CopyOutputButton";
			this.CopyOutputButton.Size = new System.Drawing.Size(75, 23);
			this.CopyOutputButton.TabIndex = 5;
			this.CopyOutputButton.Text = "Copy Output";
			this.CopyOutputButton.UseVisualStyleBackColor = true;
			// 
			// Base64Form
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(800, 450);
			this.Controls.Add(this.CopyOutputButton);
			this.Controls.Add(this.CopyInputButton);
			this.Controls.Add(this.SwitchTextButton);
			this.Controls.Add(this.ConvertToBase64Button);
			this.Controls.Add(this.panel1);
			this.Controls.Add(this.button1);
			this.Name = "Base64Form";
			this.Text = "Base64Form";
			this.panel1.ResumeLayout(false);
			this.groupBox2.ResumeLayout(false);
			this.groupBox1.ResumeLayout(false);
			this.ResumeLayout(false);

		}

		#endregion

		private System.Windows.Forms.Button button1;
		private System.Windows.Forms.Panel panel1;
		private System.Windows.Forms.GroupBox groupBox2;
		private System.Windows.Forms.GroupBox groupBox1;
		private System.Windows.Forms.RichTextBox richTextBoxOutput;
		private System.Windows.Forms.RichTextBox RichTextBoxInput;
		private System.Windows.Forms.Button ConvertToBase64Button;
		private System.Windows.Forms.Button SwitchTextButton;
		private System.Windows.Forms.Button CopyInputButton;
		private System.Windows.Forms.Button CopyOutputButton;
	}
}