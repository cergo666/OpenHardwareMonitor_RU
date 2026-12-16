using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace sergiye.Common;

public sealed class ThemedTitleBar : Control, IThemeStylesItself, IThemeApplicable
{
	private sealed class MenuHitTest : NativeWindow
	{
		private readonly MenuStrip strip;

		public MenuHitTest(MenuStrip strip)
		{
			MenuHitTest menuHitTest = this;
			this.strip = strip;
			strip.HandleCreated += delegate
			{
				menuHitTest.AssignHandle(strip.Handle);
			};
			strip.HandleDestroyed += delegate
			{
				menuHitTest.ReleaseHandle();
			};
			if (strip.IsHandleCreated)
			{
				AssignHandle(strip.Handle);
			}
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == 132 && strip.Dock == DockStyle.None)
			{
				Point point = strip.PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF)));
				if (strip.GetItemAt(point) == null)
				{
					m.Result = (IntPtr)(-1);
					return;
				}
			}
			base.WndProc(ref m);
		}
	}

	private sealed class TitleMenuRenderer : ThemedProfessionalRenderer
	{
		protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
		{
			if (!(e.ToolStrip is MenuStrip) && !(e.ToolStrip.Parent is ThemedTitleBar))
			{
				base.OnRenderItemText(e);
				return;
			}
			ThemedTitleBar themedTitleBar = e.ToolStrip.Parent as ThemedTitleBar;
			bool flag = e.Item.Selected || e.Item.Pressed;
			Color textColor = ((themedTitleBar == null || !themedTitleBar.SystemCaption || flag) ? ThemedProfessionalRenderer.GetTextColor(e.Item) : themedTitleBar.TextColor(e.Item.Enabled));
			DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, textColor, ((e.TextFormat & TextFormatFlags.HidePrefix) == 0) ? HotkeyPrefix.Show : HotkeyPrefix.Hide, ellipsis: false);
		}
	}

	public const int MinimizeButton = 8;

	public const int MaximizeButton = 9;

	public const int CloseButton = 20;

	internal const int WM_NCHITTEST = 132;

	internal const int HTTRANSPARENT = -1;

	private static readonly Color CloseHot = Color.FromArgb(232, 17, 35);

	private static readonly Color ClosePressed = Color.FromArgb(241, 112, 122);

	private readonly MenuStrip menu;

	private readonly Dictionary<int, Bitmap> icons = new Dictionary<int, Bitmap>();

	private Color color = Color.White;

	private Color inactiveColor = Color.Empty;

	private bool systemCaption;

	private bool caption;

	private bool windowActive = true;

	private int captionHeight;

	private int captionTop;

	private int reserved;

	private bool ownButtons;

	private int hotButton;

	private int pressedButton;

	private Control trailing;

	private ToolStripRenderer trailingRenderer;

	private ToolTip tip;

	private Timer tipTimer;

	private static readonly Dictionary<uint, string> SystemTexts = new Dictionary<uint, string>();

	public MenuStrip Menu => menu;

	public Control Trailing
	{
		get
		{
			return trailing;
		}
		set
		{
			if (trailing == value)
			{
				return;
			}
			if (trailing != null)
			{
				base.Controls.Remove(trailing);
				if (trailing is ToolStrip toolStrip && trailingRenderer != null)
				{
					toolStrip.Renderer = trailingRenderer;
				}
			}
			trailing = value;
			trailingRenderer = (trailing as ToolStrip)?.Renderer;
			if (trailing != null)
			{
				base.Controls.Add(trailing);
			}
			ApplyMode();
			PerformLayout();
			Invalidate();
		}
	}

	public bool CaptionMode
	{
		get
		{
			return caption;
		}
		set
		{
			if (caption != value)
			{
				caption = value;
				ApplyMode();
				PerformLayout();
				Invalidate();
			}
		}
	}

	internal bool SystemCaption => systemCaption;

	internal bool WindowActive
	{
		get
		{
			return windowActive;
		}
		set
		{
			if (windowActive != value)
			{
				windowActive = value;
				ApplyMode();
				Invalidate();
			}
		}
	}

	private Color CurrentBack
	{
		get
		{
			if (windowActive || !(inactiveColor != Color.Empty))
			{
				return color;
			}
			return inactiveColor;
		}
	}

	internal Rectangle IconBounds
	{
		get
		{
			int num = Scale(16);
			int num2 = captionTop + Math.Max(0, (VisibleHeight - num) / 2);
			return new Rectangle(Scale(8), num2, num, num);
		}
	}

	private int VisibleHeight => Math.Max(captionHeight - captionTop, 1);

	internal bool OwnButtons
	{
		get
		{
			return ownButtons;
		}
		set
		{
			if (ownButtons != value)
			{
				ownButtons = value;
				Invalidate();
			}
		}
	}

	internal int HotButton
	{
		get
		{
			return hotButton;
		}
		set
		{
			if (hotButton != value)
			{
				hotButton = value;
				InvalidateButtons();
				ShowButtonTip();
			}
		}
	}

	internal int PressedButton
	{
		get
		{
			return pressedButton;
		}
		set
		{
			if (pressedButton != value)
			{
				pressedButton = value;
				InvalidateButtons();
			}
		}
	}

	internal int OwnButtonsWidth => Buttons().Length * Scale(46);

	public ThemedTitleBar(MenuStrip menu)
	{
		ThemedTitleBar themedTitleBar = this;
		SetStyle(ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, value: true);
		base.TabStop = false;
		Dock = DockStyle.Top;
		this.menu = menu;
		if (menu != null)
		{
			base.Controls.Add(menu);
			new MenuHitTest(menu);
			menu.VisibleChanged += delegate
			{
				themedTitleBar.PerformLayout();
				themedTitleBar.Invalidate();
			};
			menu.FontChanged += delegate
			{
				themedTitleBar.PerformLayout();
			};
			menu.BackColorChanged += delegate
			{
				if (themedTitleBar.caption && menu.BackColor != themedTitleBar.CurrentBack)
				{
					menu.BackColor = themedTitleBar.CurrentBack;
				}
			};
		}
		ApplyMode();
	}

	public void ApplyTheme(Theme theme)
	{
		ApplyMode();
		Invalidate(invalidateChildren: true);
	}

	internal void SetSystemCaption(Color active, Color inactive)
	{
		systemCaption = true;
		inactiveColor = inactive;
		color = active;
		ApplyMode();
		Invalidate(invalidateChildren: true);
	}

	internal void SetThemeCaption(Color value)
	{
		systemCaption = false;
		inactiveColor = Color.Empty;
		color = value;
		ApplyMode();
		Invalidate(invalidateChildren: true);
	}

	internal Color TextColor(bool enabled)
	{
		if (systemCaption)
		{
			Color currentBack = CurrentBack;
			Color color = (((0.299 * (double)(int)currentBack.R + 0.587 * (double)(int)currentBack.G + 0.114 * (double)(int)currentBack.B) / 255.0 > 0.5) ? Color.Black : Color.White);
			if (!enabled || !windowActive)
			{
				return ThemeDraw.Mix(color, currentBack, 0.45);
			}
			return color;
		}
		Theme current = Theme.Current;
		if (!enabled || !windowActive)
		{
			return current.DisabledColor;
		}
		return current.ForegroundColor;
	}

	internal void SetCaption(int height, int reservedRight, int hiddenTop)
	{
		if (captionHeight != height || reserved != reservedRight || captionTop != hiddenTop)
		{
			captionHeight = height;
			reserved = reservedRight;
			captionTop = hiddenTop;
			PerformLayout();
			Invalidate();
		}
	}

	private int Scale(int value)
	{
		return value * Theme.DpiOf(this) / 96;
	}

	private void ApplyMode()
	{
		if (caption)
		{
			BackColor = CurrentBack;
			if (trailing is ToolStrip toolStrip)
			{
				if (!(toolStrip.Renderer is TitleMenuRenderer))
				{
					toolStrip.Renderer = new TitleMenuRenderer();
				}
				toolStrip.BackColor = CurrentBack;
			}
			if (menu != null)
			{
				menu.Dock = DockStyle.None;
				menu.AutoSize = true;
				menu.GripStyle = ToolStripGripStyle.Hidden;
				if (!(menu.Renderer is TitleMenuRenderer))
				{
					menu.Renderer = new TitleMenuRenderer();
				}
				menu.BackColor = CurrentBack;
			}
		}
		else
		{
			BackColor = (Theme.Current.StylesControls ? Theme.Current.BackgroundColor : SystemColors.Control);
			if (trailing is ToolStrip toolStrip2 && trailingRenderer != null && toolStrip2.Renderer is TitleMenuRenderer)
			{
				toolStrip2.Renderer = trailingRenderer;
				toolStrip2.BackColor = BackColor;
			}
			if (menu != null)
			{
				menu.Dock = ((trailing == null) ? DockStyle.Top : DockStyle.None);
				menu.AutoSize = true;
				menu.RenderMode = ToolStripRenderMode.ManagerRenderMode;
				menu.BackColor = BackColor;
			}
		}
	}

	protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
	{
		base.ScaleControl(factor, specified & ~BoundsSpecified.Height);
	}

	protected override void OnLayout(LayoutEventArgs levent)
	{
		int num;
		if (!caption)
		{
			num = ((trailing != null) ? 1 : 0);
			if (num == 0)
			{
				base.OnLayout(levent);
			}
		}
		else
		{
			num = 1;
		}
		bool flag = menu != null && menu.Visible;
		Size size = (flag ? menu.GetPreferredSize(Size.Empty) : Size.Empty);
		Size preferred = ((trailing != null) ? trailing.GetPreferredSize(Size.Empty) : Size.Empty);
		int num2 = (caption ? Math.Max(captionHeight, size.Height) : Math.Max(size.Height, preferred.Height));
		int num3 = (caption ? captionTop : 0);
		int num4 = (caption ? (IconBounds.Right + Scale(4)) : 0);
		if (((uint)num & (flag ? 1u : 0u)) != 0)
		{
			if (caption)
			{
				int val = Math.Max(0, base.Width - reserved - num4);
				size.Width = Math.Min(size.Width, val);
				Size size2 = new Size(val, 0);
				if (menu.MaximumSize != size2)
				{
					menu.MaximumSize = size2;
				}
			}
			else if (menu.MaximumSize != Size.Empty)
			{
				menu.MaximumSize = Size.Empty;
			}
			menu.SetBounds(num4, num3 + Math.Max(0, (num2 - num3 - size.Height) / 2), size.Width, size.Height);
		}
		if (trailing != null)
		{
			PlaceTrailing(preferred, num3, num2, flag ? menu.Right : (caption ? IconBounds.Right : 0));
		}
		if (base.Height != num2)
		{
			base.Height = num2;
		}
		Invalidate();
	}

	private void PlaceTrailing(Size preferred, int top, int height, int start)
	{
		int num = start + Scale(8);
		int num2 = base.Width - (caption ? reserved : 0) - Scale(8) - (caption ? Scale(60) : 0);
		int num3 = Math.Min(preferred.Width, num2 - num);
		bool flag = num3 >= preferred.Width / 2 && num3 > 0;
		if (trailing.Visible != flag)
		{
			trailing.Visible = flag;
		}
		if (flag)
		{
			trailing.SetBounds(num, top + Math.Max(0, (height - top - preferred.Height) / 2), num3, preferred.Height);
		}
	}

	protected override void OnTextChanged(EventArgs e)
	{
		base.OnTextChanged(e);
		Invalidate();
	}

	private void ShowButtonTip()
	{
		if (tip == null)
		{
			tip = new ToolTip();
			tipTimer = new Timer
			{
				Interval = SystemInformation.MouseHoverTime
			};
			tipTimer.Tick += delegate
			{
				tipTimer.Stop();
				if (hotButton != 0 && !base.IsDisposed)
				{
					Form form = FindForm();
					bool flag = form != null && form.WindowState == FormWindowState.Maximized;
					string text = ((hotButton == 8) ? SystemText(900u, "Minimize") : ((hotButton == 20) ? SystemText(905u, "Close") : (flag ? SystemText(903u, "Restore Down") : SystemText(901u, "Maximize"))));
					Point point = PointToClient(Cursor.Position);
					tip.Show(text, this, point.X, point.Y + Cursor.Size.Height, 5000);
				}
			};
		}
		tipTimer.Stop();
		tip.Hide(this);
		if (hotButton != 0 && ButtonEnabled(hotButton))
		{
			tipTimer.Start();
		}
	}

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr LoadLibraryEx(string file, IntPtr reserved, uint flags);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int LoadString(IntPtr module, uint id, StringBuilder buffer, int size);

	private static string SystemText(uint id, string fallback)
	{
		if (SystemTexts.TryGetValue(id, out var value))
		{
			return value;
		}
		value = fallback;
		IntPtr intPtr = LoadLibraryEx("user32.dll", IntPtr.Zero, 2u);
		if (intPtr != IntPtr.Zero)
		{
			StringBuilder stringBuilder = new StringBuilder(256);
			if (LoadString(intPtr, id, stringBuilder, stringBuilder.Capacity) > 0)
			{
				value = stringBuilder.ToString();
			}
		}
		SystemTexts[id] = value;
		return value;
	}

	private int[] Buttons()
	{
		Form form = FindForm();
		if (form == null || !form.ControlBox)
		{
			return new int[0];
		}
		if (!form.MinimizeBox && !form.MaximizeBox)
		{
			return new int[1] { 20 };
		}
		return new int[3] { 8, 9, 20 };
	}

	private void InvalidateButtons()
	{
		if (ownButtons && reserved > 0)
		{
			Invalidate(new Rectangle(base.Width - reserved, 0, reserved, base.Height));
		}
	}

	private Rectangle ButtonBounds(int index, int count)
	{
		int num = reserved / Math.Max(1, count);
		return new Rectangle(base.Width - reserved + index * num, captionTop, (index == count - 1) ? (reserved - (count - 1) * num) : num, VisibleHeight);
	}

	internal int ButtonAt(Point point)
	{
		if (!ownButtons || reserved <= 0)
		{
			return 0;
		}
		int[] array = Buttons();
		for (int i = 0; i < array.Length; i++)
		{
			if (ButtonBounds(i, array.Length).Contains(point))
			{
				return array[i];
			}
		}
		return 0;
	}

	private bool ButtonEnabled(int code)
	{
		Form form = FindForm();
		if (form == null)
		{
			return true;
		}
		return code switch
		{
			9 => form.MaximizeBox, 
			8 => form.MinimizeBox, 
			_ => true, 
		};
	}

	private void DrawButtons(Graphics g)
	{
		Color color = TextColor(enabled: true);
		Form form = FindForm();
		bool maximized = form != null && form.WindowState == FormWindowState.Maximized;
		int[] array = Buttons();
		for (int i = 0; i < array.Length; i++)
		{
			Rectangle rectangle = ButtonBounds(i, array.Length);
			bool flag = ButtonEnabled(array[i]);
			bool flag2 = array[i] == 20;
			bool flag3 = flag && pressedButton == array[i];
			bool flag4 = flag && (hotButton == array[i] || flag3);
			using (SolidBrush brush = new SolidBrush((!flag4) ? BackColor : ((!flag2) ? ThemeDraw.Mix(BackColor, color, flag3 ? 0.2 : 0.1) : (flag3 ? ClosePressed : CloseHot))))
			{
				g.FillRectangle(brush, rectangle);
			}
			DrawGlyph(g, rectangle, array[i], maximized, (flag2 && flag4) ? Color.White : (flag ? color : TextColor(enabled: false)));
		}
	}

	private void DrawGlyph(Graphics g, Rectangle button, int code, bool maximized, Color glyph)
	{
		int num = Scale(10);
		int num2 = button.Left + (button.Width - num) / 2;
		int num3 = button.Top + (button.Height - num) / 2;
		using Pen pen = new Pen(glyph, Math.Max(1, Theme.DpiOf(this) / 96));
		switch (code)
		{
		case 8:
			g.DrawLine(pen, num2, num3 + num / 2, num2 + num, num3 + num / 2);
			return;
		case 9:
			if (!maximized)
			{
				g.DrawRectangle(pen, num2, num3, num, num);
				return;
			}
			break;
		}
		if (code == 9)
		{
			int num4 = Scale(2);
			g.DrawRectangle(pen, num2, num3 + num4, num - num4, num - num4);
			g.DrawLine(pen, num2 + num4, num3 + num4, num2 + num4, num3);
			g.DrawLine(pen, num2 + num4, num3, num2 + num, num3);
			g.DrawLine(pen, num2 + num, num3, num2 + num, num3 + num - num4);
			g.DrawLine(pen, num2 + num, num3 + num - num4, num2 + num - num4, num3 + num - num4);
		}
		else
		{
			g.DrawLine(pen, num2, num3, num2 + num, num3 + num);
			g.DrawLine(pen, num2 + num, num3, num2, num3 + num);
		}
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		Graphics graphics = e.Graphics;
		using (SolidBrush brush = new SolidBrush(BackColor))
		{
			graphics.FillRectangle(brush, base.ClientRectangle);
		}
		if (!caption)
		{
			return;
		}
		if (reserved > 0 && ownButtons)
		{
			DrawButtons(graphics);
		}
		else if (reserved > 0)
		{
			graphics.CompositingMode = CompositingMode.SourceCopy;
			using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(0, 0, 0, 0)))
			{
				graphics.FillRectangle(brush2, base.Width - reserved, 0, reserved, base.Height);
			}
			graphics.CompositingMode = CompositingMode.SourceOver;
		}
		Rectangle iconBounds = IconBounds;
		Icon icon = FindForm()?.Icon;
		if (icon != null)
		{
			if (!icons.TryGetValue(iconBounds.Width, out var value))
			{
				using Icon icon2 = new Icon(icon, iconBounds.Size);
				value = (icons[iconBounds.Width] = icon2.ToBitmap());
			}
			InterpolationMode interpolationMode = graphics.InterpolationMode;
			graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
			graphics.DrawImage(value, iconBounds);
			graphics.InterpolationMode = interpolationMode;
		}
		int num = ((trailing != null && trailing.Visible) ? trailing.Right : ((menu != null && menu.Visible) ? menu.Right : iconBounds.Right)) + Scale(12);
		int num2 = base.Width - reserved - Scale(8);
		if (num2 > num && TextFits(graphics, Text, SystemFonts.CaptionFont, num2 - num))
		{
			DrawText(graphics, Text, SystemFonts.CaptionFont, new Rectangle(num, captionTop, num2 - num, VisibleHeight), TextColor(enabled: true), HotkeyPrefix.None, ellipsis: true);
		}
	}

	private static bool TextFits(Graphics g, string text, Font font, int width)
	{
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		string text2 = ((text.Length <= 3) ? text : (text.Substring(0, 3) + "…"));
		return g.MeasureString(text2, font).Width <= (float)width;
	}

	internal static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color textColor, HotkeyPrefix prefix, bool ellipsis)
	{
		using StringFormat stringFormat = new StringFormat(StringFormatFlags.NoWrap);
		using SolidBrush brush = new SolidBrush(textColor);
		stringFormat.LineAlignment = StringAlignment.Center;
		stringFormat.HotkeyPrefix = prefix;
		stringFormat.Trimming = (ellipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None);
		TextRenderingHint textRenderingHint = g.TextRenderingHint;
		g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
		g.DrawString(text, font, brush, bounds, stringFormat);
		g.TextRenderingHint = textRenderingHint;
	}

	protected override void WndProc(ref Message m)
	{
		if (m.Msg == 132 && caption)
		{
			m.Result = (IntPtr)(-1);
		}
		else
		{
			base.WndProc(ref m);
		}
	}

	protected override void Dispose(bool disposing)
	{
		if (disposing)
		{
			tipTimer?.Dispose();
			tip?.Dispose();
			foreach (Bitmap value in icons.Values)
			{
				value.Dispose();
			}
			icons.Clear();
		}
		base.Dispose(disposing);
	}
}
