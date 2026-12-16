using System.Drawing;
using System.Windows.Forms;

namespace sergiye.Common;

public class ThemedColorTable : ProfessionalColorTable
{
	private static Theme T => Theme.Current;

	private static bool Styled => Theme.Current.StylesControls;

	public override Color ToolStripDropDownBackground
	{
		get
		{
			if (!Styled)
			{
				return base.ToolStripDropDownBackground;
			}
			return T.BackgroundColor;
		}
	}

	public override Color ImageMarginGradientBegin
	{
		get
		{
			if (!Styled)
			{
				return base.ImageMarginGradientBegin;
			}
			return T.BackgroundColor;
		}
	}

	public override Color ImageMarginGradientMiddle
	{
		get
		{
			if (!Styled)
			{
				return base.ImageMarginGradientMiddle;
			}
			return T.BackgroundColor;
		}
	}

	public override Color ImageMarginGradientEnd
	{
		get
		{
			if (!Styled)
			{
				return base.ImageMarginGradientEnd;
			}
			return T.BackgroundColor;
		}
	}

	public override Color MenuBorder
	{
		get
		{
			if (!Styled)
			{
				return base.MenuBorder;
			}
			return T.StrongLineColor;
		}
	}

	public override Color MenuItemBorder
	{
		get
		{
			if (!Styled)
			{
				return base.MenuItemBorder;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color MenuItemSelected
	{
		get
		{
			if (!Styled)
			{
				return base.MenuItemSelected;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color MenuItemSelectedGradientBegin
	{
		get
		{
			if (!Styled)
			{
				return base.MenuItemSelectedGradientBegin;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color MenuItemSelectedGradientEnd
	{
		get
		{
			if (!Styled)
			{
				return base.MenuItemSelectedGradientEnd;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color MenuItemPressedGradientBegin
	{
		get
		{
			if (!Styled)
			{
				return base.MenuItemPressedGradientBegin;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color MenuItemPressedGradientMiddle
	{
		get
		{
			if (!Styled)
			{
				return base.MenuItemPressedGradientMiddle;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color MenuItemPressedGradientEnd
	{
		get
		{
			if (!Styled)
			{
				return base.MenuItemPressedGradientEnd;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonSelectedHighlight
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonSelectedHighlight;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonSelectedGradientBegin
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonSelectedGradientBegin;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonSelectedGradientMiddle
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonSelectedGradientMiddle;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonSelectedGradientEnd
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonSelectedGradientEnd;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonSelectedBorder
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonSelectedBorder;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonPressedHighlight
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonPressedHighlight;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonPressedGradientBegin
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonPressedGradientBegin;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonPressedGradientMiddle
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonPressedGradientMiddle;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonPressedGradientEnd
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonPressedGradientEnd;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonPressedBorder
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonPressedBorder;
			}
			return T.StrongLineColor;
		}
	}

	public override Color ButtonCheckedHighlight
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonCheckedHighlight;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonCheckedGradientBegin
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonCheckedGradientBegin;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonCheckedGradientMiddle
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonCheckedGradientMiddle;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color ButtonCheckedGradientEnd
	{
		get
		{
			if (!Styled)
			{
				return base.ButtonCheckedGradientEnd;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color CheckBackground
	{
		get
		{
			if (!Styled)
			{
				return base.CheckBackground;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color CheckSelectedBackground
	{
		get
		{
			if (!Styled)
			{
				return base.CheckSelectedBackground;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color CheckPressedBackground
	{
		get
		{
			if (!Styled)
			{
				return base.CheckPressedBackground;
			}
			return T.SelectedBackgroundColor;
		}
	}

	public override Color SeparatorDark
	{
		get
		{
			if (!Styled)
			{
				return base.SeparatorDark;
			}
			return T.StrongLineColor;
		}
	}

	public override Color SeparatorLight
	{
		get
		{
			if (!Styled)
			{
				return base.SeparatorLight;
			}
			return T.BackgroundColor;
		}
	}
}
