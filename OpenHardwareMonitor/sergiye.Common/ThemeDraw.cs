using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace sergiye.Common;

public static class ThemeDraw
{
	public static Color Mix(Color first, Color second, double part)
	{
		return Color.FromArgb((int)Math.Round((double)(int)first.R + (double)(second.R - first.R) * part), (int)Math.Round((double)(int)first.G + (double)(second.G - first.G) * part), (int)Math.Round((double)(int)first.B + (double)(second.B - first.B) * part));
	}

	public static Color ContrastText(Color back, Theme theme)
	{
		Color foregroundColor = theme.ForegroundColor;
		Color backgroundColor = theme.BackgroundColor;
		if (!(Math.Abs(Luminance(back) - Luminance(foregroundColor)) >= Math.Abs(Luminance(back) - Luminance(backgroundColor))))
		{
			return backgroundColor;
		}
		return foregroundColor;
	}

	private static double Luminance(Color color)
	{
		return (0.299 * (double)(int)color.R + 0.587 * (double)(int)color.G + 0.114 * (double)(int)color.B) / 255.0;
	}

	public static void DrawCheckBox(Graphics g, Rectangle box, CheckState state, Theme theme)
	{
		bool flag = state != CheckState.Unchecked;
		using (SolidBrush brush = new SolidBrush(flag ? theme.SelectedBackgroundColor : theme.BackgroundColor))
		{
			g.FillRectangle(brush, box);
		}
		using (Pen pen = new Pen(theme.StrongLineColor))
		{
			g.DrawRectangle(pen, box.X, box.Y, box.Width - 1, box.Height - 1);
		}
		if (!flag)
		{
			return;
		}
		SmoothingMode smoothingMode = g.SmoothingMode;
		g.SmoothingMode = SmoothingMode.AntiAlias;
		int num = Math.Min(box.Height, box.Width) / 3;
		using (Pen pen2 = new Pen(theme.SelectedForegroundColor, 2f))
		{
			if (state == CheckState.Checked)
			{
				g.DrawLines(pen2, new Point[3]
				{
					new Point(box.Left + num, box.Top + box.Height / 2),
					new Point(box.Left + box.Width / 2 - 1, box.Bottom - num),
					new Point(box.Right - num, box.Top + num)
				});
			}
			else
			{
				g.DrawLine(pen2, box.Left + num, box.Top + box.Height / 2, box.Right - num, box.Top + box.Height / 2);
			}
		}
		g.SmoothingMode = smoothingMode;
	}

	public static void DrawListViewHeader(DrawListViewColumnHeaderEventArgs e, Theme theme, SortOrder sortOrder = SortOrder.None)
	{
		using (SolidBrush brush = new SolidBrush(Mix(theme.BackgroundColor, theme.ForegroundColor, 0.05)))
		{
			e.Graphics.FillRectangle(brush, e.Bounds);
		}
		using (Pen pen = new Pen(theme.StrongLineColor))
		{
			e.Graphics.DrawLine(pen, e.Bounds.Right - 1, e.Bounds.Top + 3, e.Bounds.Right - 1, e.Bounds.Bottom - 4);
			e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
		}
		TextFormatFlags textFormatFlags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
		switch (e.Header.TextAlign)
		{
		case HorizontalAlignment.Right:
			textFormatFlags |= TextFormatFlags.Right;
			break;
		case HorizontalAlignment.Center:
			textFormatFlags |= TextFormatFlags.HorizontalCenter;
			break;
		}
		Rectangle bounds = Rectangle.Inflate(e.Bounds, -5, 0);
		if (sortOrder != SortOrder.None)
		{
			bounds.Width -= 14;
			int num = e.Bounds.Right - 8 - 8;
			int num2 = e.Bounds.Top + (e.Bounds.Height - 4) / 2;
			Point[] points = ((sortOrder != SortOrder.Ascending) ? new Point[3]
			{
				new Point(num, num2),
				new Point(num + 8, num2),
				new Point(num + 4, num2 + 4)
			} : new Point[3]
			{
				new Point(num, num2 + 4),
				new Point(num + 8, num2 + 4),
				new Point(num + 4, num2)
			});
			using SolidBrush brush2 = new SolidBrush(theme.ForegroundColor);
			e.Graphics.FillPolygon(brush2, points);
		}
		TextRenderer.DrawText(e.Graphics, e.Header.Text, e.Font, bounds, theme.ForegroundColor, textFormatFlags);
	}
}
