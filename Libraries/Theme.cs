using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Spawacz_DevTools
{
	internal static class AppIcon
	{
		private static Icon _icon;
		public static Icon Icon => _icon ??= Create();

		public static Bitmap Draw(int size)
		{
			using var icon = new Icon(Icon, size, size);
			return icon.ToBitmap();
		}

		private static Icon Create()
		{
			using var stream = typeof(AppIcon).Assembly.GetManifestResourceStream("Spawacz_DevTools.AppIcon.ico")
				?? throw new InvalidOperationException("The application icon resource is missing.");
			using var icon = new Icon(stream);
			return (Icon)icon.Clone();
		}
	}

	internal static class Theme
	{
		public static Color Accent => Color.FromArgb(0, 120, 212);
		public static Color AccentHover => Color.FromArgb(16, 137, 232);
		public static Color Success => Color.FromArgb(16, 137, 62);
		public static bool Dark => AppSettings.Current.DarkMode;
		public static Color Back => Dark ? Color.FromArgb(32, 32, 36) : Color.FromArgb(243, 245, 249);
		public static Color Surface => Dark ? Color.FromArgb(45, 45, 52) : Color.White;
		public static Color Text => Dark ? Color.FromArgb(240, 240, 240) : Color.FromArgb(32, 32, 32);
		public static Color Muted => Dark ? Color.FromArgb(160, 160, 170) : Color.FromArgb(100, 100, 110);
		public static Font BaseFont { get; } = new Font("Segoe UI", 9f);

		private static readonly ConditionalWeakTable<Control, object> Hooked = new ConditionalWeakTable<Control, object>();

		public static void Apply(Control root)
		{
			if (root is Form f)
			{
				f.Icon = AppIcon.Icon;
				f.BackColor = Back;
				f.ForeColor = Text;
				f.Font = BaseFont;
			}
			Style(root);
			foreach (Control c in root.Controls) Apply(c);

			if (!Hooked.TryGetValue(root, out _))
			{
				Hooked.Add(root, null);
				root.ControlAdded += (s, e) => Apply(e.Control);
			}
		}

		private static void Style(Control c)
		{
			switch (c)
			{
				case Form _:
					break;
				case Button b:
					StyleButton(b);
					break;
				case GroupBox g:
					g.BackColor = Surface;
					g.ForeColor = Text;
					g.FlatStyle = FlatStyle.Standard;
					break;
				case TextBoxBase t:
					t.BackColor = Surface;
					t.ForeColor = Text;
					t.BorderStyle = BorderStyle.FixedSingle;
					break;
				case ListView lv:
					lv.BackColor = Surface;
					lv.ForeColor = Text;
					lv.BorderStyle = BorderStyle.FixedSingle;
					break;
				case ComboBox cb:
					cb.BackColor = Surface;
					cb.ForeColor = Text;
					cb.FlatStyle = FlatStyle.Flat;
					break;
				case ProgressBar _:
					break;
				case Label l:
					if ((l.Tag as string) == "keep") break;
					l.ForeColor = Text;
					l.BackColor = Color.Transparent;
					break;
				case CheckBox _:
				case RadioButton _:
					c.ForeColor = Text;
					c.BackColor = Color.Transparent;
					break;
				default: // panels, user controls
					c.BackColor = c.Parent is GroupBox || c is UserControl ? Surface : Back;
					c.ForeColor = Text;
					break;
			}
		}

		private static void StyleButton(Button b)
		{
			b.FlatStyle = FlatStyle.Flat;
			b.FlatAppearance.BorderSize = 0;
			b.FlatAppearance.MouseOverBackColor = AccentHover;
			b.FlatAppearance.MouseDownBackColor = Accent;
			b.BackColor = Accent;
			b.ForeColor = Color.White;
			b.UseVisualStyleBackColor = false;
			b.Cursor = Cursors.Hand;
		}
	}
}
