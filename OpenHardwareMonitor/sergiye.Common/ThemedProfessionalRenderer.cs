using System;
using System.Drawing;
using System.Windows.Forms;

namespace sergiye.Common;

public class ThemedProfessionalRenderer : ToolStripProfessionalRenderer
{
	private static bool Disabled => !Theme.Current.StylesControls;

	public static Func<Image, Image> ImageAdapter { get; set; }

	public ThemedProfessionalRenderer()
		: base(new ThemedColorTable())
	{
		base.RoundedEdges = false;
	}

	protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
	{
		base.RoundedEdges = Disabled;
		if (Disabled || e.ToolStrip is ToolStripDropDown)
		{
			base.OnRenderToolStripBackground(e);
			return;
		}
		using SolidBrush brush = new SolidBrush(e.ToolStrip.BackColor);
		e.Graphics.FillRectangle(brush, e.AffectedBounds);
	}

	protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
	{
		if (Disabled || e.ToolStrip is ToolStripDropDown)
		{
			base.OnRenderToolStripBorder(e);
		}
	}

	protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
	{
		if (!Disabled)
		{
			e.TextColor = GetTextColor(e.Item);
		}
		base.OnRenderItemText(e);
	}

	protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
	{
		Func<Image, Image> func = (Disabled ? null : ImageAdapter);
		if (func != null && e.Image != null)
		{
			Image image = func(e.Image);
			if (image != e.Image)
			{
				e = new ToolStripItemImageRenderEventArgs(e.Graphics, e.Item, image, e.ImageRectangle);
			}
		}
		base.OnRenderItemImage(e);
	}

	protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
	{
		if (!Disabled)
		{
			e.ArrowColor = ((e.Item != null) ? GetTextColor(e.Item) : Theme.Current.ForegroundColor);
		}
		base.OnRenderArrow(e);
	}

	protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
	{
		Rectangle imageRectangle = e.ImageRectangle;
		if (Disabled || imageRectangle.Width <= 0 || imageRectangle.Height <= 0)
		{
			base.OnRenderItemCheck(e);
		}
		else
		{
			ThemeDraw.DrawCheckBox(e.Graphics, imageRectangle, CheckState.Checked, Theme.Current);
		}
	}

	protected static Color GetTextColor(ToolStripItem item)
	{
		Theme current = Theme.Current;
		if (!item.Enabled)
		{
			return current.DisabledColor;
		}
		if (!item.Selected && !item.Pressed)
		{
			return current.ForegroundColor;
		}
		return current.SelectedForegroundColor;
	}
}
