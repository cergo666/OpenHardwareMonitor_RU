using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Microsoft.Win32;

namespace sergiye.Common;

public abstract class Theme
{
	public const string SkipThemeTag = "sergiye.Common.Theme.SkipThemeTag";

	public const string SkipThemeWithChildsTag = "sergiye.Common.Theme.SkipThemeWithChildsTag";

	public const string SkipThemeSubItems = "sergiye.Common.Theme.SkipThemeSubItems";

	private static Theme current;

	public static Action OnCurrentChanged;

	public static Func<Control, Theme, bool> OnApplyToControl;

	public static Func<Control, Theme, bool> OnBeforeApplyToControl;

	public static Action<Control, Theme> OnAfterApplyToControl;

	private static readonly ConditionalWeakTable<Control, Action> Originals = new ConditionalWeakTable<Control, Action>();

	private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;

	private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

	private const int DWMWA_BORDER_COLOR = 34;

	private const int DWMWA_COLOR_DEFAULT = -1;

	private const int DWMWA_CAPTION_COLOR = 35;

	private const int DWMWA_TEXT_COLOR = 36;

	private const int DWMWA_MICA_EFFECT = 1029;

	public static Theme Current
	{
		get
		{
			if (current == null)
			{
				current = new LightTheme();
				CurrentColorsChanged();
			}
			return current;
		}
		set
		{
			current = value;
			SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
			IsAutoThemeEnabled = false;
			UpdateDrawResources();
			foreach (Form openForm in Application.OpenForms)
			{
				current.Apply(openForm);
			}
			OnCurrentChanged?.Invoke();
		}
	}

	public static bool IsAutoThemeEnabled { get; private set; }

	public static bool IsThemedCheckboxEnabled { get; set; } = true;

	public static bool IsThemedRadioButtonEnabled { get; set; } = true;

	public static bool RefreshTitleBarByVisibility { get; set; } = true;

	public bool IsDark => WindowTitleBarFallbackToImmersiveDarkMode;

	public virtual bool IsFixedTheme => false;

	public static bool AppsUseLightTheme
	{
		get
		{
			if (Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", null) is int num)
			{
				return num > 0;
			}
			return true;
		}
	}

	public string Id { get; }

	public string DisplayName { get; }

	public virtual Color BackgroundColor { get; protected set; }

	public virtual Color ForegroundColor { get; protected set; }

	public virtual Color HyperlinkColor { get; protected set; }

	public virtual Color LineColor { get; protected set; }

	public virtual Color StrongLineColor { get; protected set; }

	public virtual Color SelectedBackgroundColor { get; protected set; }

	public virtual Color SelectedForegroundColor { get; protected set; }

	public virtual Color DisabledColor { get; protected set; }

	public virtual Color MessageColor { get; protected set; }

	public virtual Color InfoColor { get; protected set; }

	public virtual Color WarnColor { get; protected set; }

	public virtual bool WindowTitleBarFallbackToImmersiveDarkMode { get; protected set; }

	public virtual bool StylesControls => true;

	internal static Brush BackgroundBrush { get; private set; }

	internal static Brush ForegroundBrush { get; private set; }

	internal static Brush SelectedBackBrush { get; private set; }

	internal static Brush SelectedForeBrush { get; private set; }

	internal static Pen SelectedForePen { get; private set; }

	internal static Pen ForegroundPen { get; private set; }

	internal static Pen LinePen { get; private set; }

	private static void FindNamedTheme(string id, string resourcesPath, ref Theme theme)
	{
		foreach (Theme allTheme in CustomTheme.GetAllThemes("themes", resourcesPath))
		{
			if (allTheme.Id == id)
			{
				theme = allTheme;
				break;
			}
		}
	}

	private static void CreateMenuRenderer(ref ToolStripRenderer renderer)
	{
		renderer = new ThemedProfessionalRenderer();
	}

	private static void ShowMenuItemsAsCheckboxes()
	{
		ToolStripRadioButtonMenuItem.DisplayAsCheckboxes = true;
	}

	[DllImport("user32.dll")]
	private static extern uint GetDpiForWindow(IntPtr hwnd);

	public static int DpiOf(Control control)
	{
		if (control != null && control.IsHandleCreated)
		{
			try
			{
				int dpiForWindow = (int)GetDpiForWindow(control.Handle);
				if (dpiForWindow > 0)
				{
					return dpiForWindow;
				}
			}
			catch (EntryPointNotFoundException)
			{
			}
		}
		return control?.DeviceDpi ?? 96;
	}

	internal static Theme FindTheme(string id, string resourcesPath)
	{
		Theme theme = null;
		FindNamedTheme(id, resourcesPath, ref theme);
		return theme;
	}

	internal static ToolStripRenderer MenuRenderer()
	{
		ToolStripRenderer renderer = null;
		CreateMenuRenderer(ref renderer);
		return renderer;
	}

	internal static void AttachBorder(Control control)
	{
	}

	internal static void UseCheckboxMenuItems()
	{
		ShowMenuItemsAsCheckboxes();
	}

	public static bool SupportsAutoThemeSwitching()
	{
		if (Registry.GetValue("HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", -1) is int num)
		{
			return num != -1;
		}
		return false;
	}

	public static void SetAutoTheme()
	{
		if (AppsUseLightTheme)
		{
			if (!(Current is LightTheme))
			{
				Current = new LightTheme();
			}
		}
		else if (!(Current is DarkTheme))
		{
			Current = new DarkTheme();
		}
		if (SupportsAutoThemeSwitching())
		{
			SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;
			SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;
			IsAutoThemeEnabled = true;
			OnCurrentChanged?.Invoke();
		}
	}

	private static void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
	{
		if (AppsUseLightTheme)
		{
			if (Current is LightTheme)
			{
				return;
			}
		}
		else if (Current is DarkTheme)
		{
			return;
		}
		SetAutoTheme();
	}

	protected Theme(string id, string displayName)
	{
		Id = id;
		DisplayName = displayName;
	}

	public void Apply(Form form)
	{
		if (form.IsHandleCreated)
		{
			ApplyWindowFrame(form);
		}
		else
		{
			form.HandleCreated -= Form_HandleCreated;
			form.HandleCreated += Form_HandleCreated;
		}
		if (StylesControls)
		{
			Remember(form);
			form.BackColor = BackgroundColor;
		}
		else
		{
			Restore(form);
		}
		foreach (Control control in form.Controls)
		{
			Apply(control);
		}
		if (RefreshTitleBarByVisibility && form.Visible && !OSHelper.IsWindows11OrGreater)
		{
			form.Visible = false;
			form.Visible = true;
		}
	}

	private static void Form_HandleCreated(object sender, EventArgs e)
	{
		if (sender is Form form)
		{
			Current.ApplyWindowFrame(form);
		}
	}

	private void ApplyWindowFrame(Form form)
	{
		if (OSHelper.IsWin10_1809_OrGreater)
		{
			int attr = (OSHelper.IsWin10_20H1_OrGreater ? 20 : 19);
			int attrValue = (WindowTitleBarFallbackToImmersiveDarkMode ? 1 : 0);
			DwmSetWindowAttribute(form.Handle, attr, ref attrValue, 4);
		}
		if (OSHelper.IsWindows11OrGreater)
		{
			int attrValue2 = (StylesControls ? ColorTranslator.ToWin32(BackgroundColor) : (-1));
			DwmSetWindowAttribute(form.Handle, 35, ref attrValue2, 4);
			attrValue2 = (StylesControls ? ColorTranslator.ToWin32(ForegroundColor) : (-1));
			DwmSetWindowAttribute(form.Handle, 36, ref attrValue2, 4);
		}
	}

	public void Apply(Control control)
	{
		control.SuspendLayout();
		try
		{
			string text = control.Tag as string;
			if (!StylesControls)
			{
				foreach (Control control4 in control.Controls)
				{
					Apply(control4);
				}
				Unstyle(control);
				return;
			}
			if (text == null || (!"sergiye.Common.Theme.SkipThemeTag".Equals(text) && !"sergiye.Common.Theme.SkipThemeWithChildsTag".Equals(text)))
			{
				ApplyInner(control);
			}
			else
			{
				ApplyCommon(control);
			}
			if (text != null && "sergiye.Common.Theme.SkipThemeWithChildsTag".Equals(text))
			{
				return;
			}
			foreach (Control control5 in control.Controls)
			{
				Apply(control5);
			}
		}
		finally
		{
			control.ResumeLayout(performLayout: true);
		}
	}

	private void ApplyInner(Control control)
	{
		Remember(control);
		if (OnBeforeApplyToControl == null || !OnBeforeApplyToControl(control, this))
		{
			ApplyByType(control);
		}
		ApplyCommon(control);
		OnAfterApplyToControl?.Invoke(control, this);
	}

	private void ApplyByType(Control control)
	{
		if (!(control is Button button))
		{
			if (!(control is ComboBox comboBox))
			{
				if (!(control is CheckBox checkBox))
				{
					if (!(control is RadioButton radioButton))
					{
						if (!(control is LinkLabel linkLabel))
						{
							if (!(control is ListBox listBox))
							{
								if (!(control is ListView listView))
								{
									if (!(control is TabControl tabControl))
									{
										if (!(control is TabPage tabPage))
										{
											if (!(control is GroupBox groupBox))
											{
												if (!(control is PropertyGrid propertyGrid))
												{
													if (!(control is DataGridView dataGridView))
													{
														if (!(control is NumericUpDown numericUpDown))
														{
															if (!(control is DateTimePicker dateTimePicker))
															{
																if (control is ProgressBar)
																{
																	control.ResetBackColor();
																	control.ResetForeColor();
																}
																else if (OnApplyToControl == null || !OnApplyToControl(control, current))
																{
																	control.BackColor = BackgroundColor;
																	control.ForeColor = ForegroundColor;
																}
															}
															else
															{
																dateTimePicker.BackColor = BackgroundColor;
																dateTimePicker.ForeColor = ForegroundColor;
															}
														}
														else
														{
															numericUpDown.BackColor = BackgroundColor;
															numericUpDown.ForeColor = ForegroundColor;
														}
														return;
													}
													dataGridView.EnableHeadersVisualStyles = false;
													dataGridView.BackgroundColor = BackgroundColor;
													dataGridView.GridColor = LineColor;
													dataGridView.DefaultCellStyle.BackColor = BackgroundColor;
													dataGridView.DefaultCellStyle.ForeColor = ForegroundColor;
													dataGridView.DefaultCellStyle.SelectionBackColor = SelectedBackgroundColor;
													dataGridView.DefaultCellStyle.SelectionForeColor = SelectedForegroundColor;
													Color color = ThemeDraw.Mix(BackgroundColor, ForegroundColor, 0.06);
													DataGridViewCellStyle[] array = new DataGridViewCellStyle[2] { dataGridView.ColumnHeadersDefaultCellStyle, dataGridView.RowHeadersDefaultCellStyle };
													foreach (DataGridViewCellStyle obj in array)
													{
														obj.BackColor = color;
														obj.ForeColor = ForegroundColor;
														obj.SelectionBackColor = color;
														obj.SelectionForeColor = ForegroundColor;
													}
													dataGridView.CellPainting -= DataGridView_CellPainting;
													dataGridView.CellPainting += DataGridView_CellPainting;
												}
												else
												{
													propertyGrid.BackColor = BackgroundColor;
													propertyGrid.ForeColor = ForegroundColor;
													propertyGrid.CategoryForeColor = ForegroundColor;
													propertyGrid.CategorySplitterColor = LineColor;
													propertyGrid.CommandsActiveLinkColor = HyperlinkColor;
													propertyGrid.CommandsDisabledLinkColor = InfoColor;
													propertyGrid.CommandsLinkColor = HyperlinkColor;
													propertyGrid.CommandsBackColor = BackgroundColor;
													propertyGrid.CommandsBorderColor = LineColor;
													propertyGrid.CommandsForeColor = ForegroundColor;
													propertyGrid.DisabledItemForeColor = InfoColor;
													propertyGrid.LineColor = LineColor;
													propertyGrid.SelectedItemWithFocusBackColor = SelectedBackgroundColor;
													propertyGrid.SelectedItemWithFocusForeColor = SelectedForegroundColor;
													propertyGrid.ViewBackColor = BackgroundColor;
													propertyGrid.ViewBorderColor = StrongLineColor;
													propertyGrid.ViewForeColor = ForegroundColor;
												}
											}
											else
											{
												groupBox.BackColor = BackgroundColor;
												groupBox.ForeColor = ForegroundColor;
											}
										}
										else
										{
											tabPage.UseVisualStyleBackColor = true;
											tabPage.BorderStyle = BorderStyle.None;
											control.BackColor = BackgroundColor;
											control.ForeColor = ForegroundColor;
										}
									}
									else
									{
										control.BackColor = BackgroundColor;
										control.ForeColor = ForegroundColor;
										tabControl.DrawMode = TabDrawMode.OwnerDrawFixed;
										tabControl.DrawItem -= TabControl_DrawItem;
										tabControl.DrawItem += TabControl_DrawItem;
									}
								}
								else
								{
									control.BackColor = BackgroundColor;
									control.ForeColor = ForegroundColor;
									listView.OwnerDraw = true;
									listView.DrawColumnHeader -= ListView_DrawColumnHeader;
									listView.DrawColumnHeader += ListView_DrawColumnHeader;
									listView.DrawSubItem -= ListView_DrawSubItem;
									listView.DrawSubItem += ListView_DrawSubItem;
								}
							}
							else
							{
								listBox.ForeColor = ForegroundColor;
								listBox.BackColor = BackgroundColor;
							}
						}
						else
						{
							linkLabel.LinkColor = HyperlinkColor;
						}
					}
					else
					{
						radioButton.ForeColor = ForegroundColor;
						radioButton.BackColor = radioButton.Parent?.BackColor ?? BackgroundColor;
						radioButton.FlatStyle = FlatStyle.Flat;
						radioButton.Paint -= RadioButton_DrawItem;
						radioButton.Paint += RadioButton_DrawItem;
					}
				}
				else
				{
					checkBox.ForeColor = ForegroundColor;
					checkBox.BackColor = checkBox.Parent?.BackColor ?? BackgroundColor;
					checkBox.FlatStyle = FlatStyle.Flat;
					checkBox.Paint -= CheckBox_DrawItem;
					checkBox.Paint += CheckBox_DrawItem;
					if (checkBox.Appearance == Appearance.Button)
					{
						checkBox.Paint -= CheckBox_DrawButtonItem;
						checkBox.Paint += CheckBox_DrawButtonItem;
						checkBox.MouseEnter -= Button_MouseEnter;
						checkBox.MouseLeave -= Button_MouseLeave;
						checkBox.MouseEnter += Button_MouseEnter;
						checkBox.MouseLeave += Button_MouseLeave;
					}
				}
			}
			else
			{
				comboBox.ForeColor = ForegroundColor;
				comboBox.BackColor = BackgroundColor;
				comboBox.FlatStyle = FlatStyle.Flat;
				comboBox.DrawMode = DrawMode.OwnerDrawFixed;
				comboBox.DrawItem -= ComboBox_DrawItem;
				comboBox.DrawItem += ComboBox_DrawItem;
				comboBox.SizeChanged -= ComboBox_SizeChanged;
				comboBox.SizeChanged += ComboBox_SizeChanged;
			}
		}
		else
		{
			button.BackColor = BackgroundColor;
			button.ForeColor = ForegroundColor;
			button.FlatStyle = FlatStyle.Flat;
			button.FlatAppearance.BorderColor = ForegroundColor;
			button.FlatAppearance.MouseOverBackColor = SelectedBackgroundColor;
			button.MouseEnter -= Button_MouseEnter;
			button.MouseLeave -= Button_MouseLeave;
			button.MouseEnter += Button_MouseEnter;
			button.MouseLeave += Button_MouseLeave;
		}
	}

	private static void Remember(Control control)
	{
		if (!Originals.TryGetValue(control, out var _))
		{
			Originals.Add(control, Capture(control));
		}
	}

	private static void Restore(Control control)
	{
		if (Originals.TryGetValue(control, out var value))
		{
			value();
		}
	}

	private static Action CaptureColors(Control control, bool assignBack = false)
	{
		PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(control);
		Color back = control.BackColor;
		Color fore = control.ForeColor;
		bool backSet = properties["BackColor"]?.ShouldSerializeValue(control) ?? true;
		bool foreSet = properties["ForeColor"]?.ShouldSerializeValue(control) ?? true;
		return delegate
		{
			if (backSet || assignBack)
			{
				control.BackColor = back;
			}
			else
			{
				control.ResetBackColor();
			}
			if (foreSet)
			{
				control.ForeColor = fore;
			}
			else
			{
				control.ResetForeColor();
			}
		};
	}

	private static Action CaptureStyle(DataGridViewCellStyle style)
	{
		Color back = style.BackColor;
		Color fore = style.ForeColor;
		Color selectionBack = style.SelectionBackColor;
		Color selectionFore = style.SelectionForeColor;
		return delegate
		{
			style.BackColor = back;
			style.ForeColor = fore;
			style.SelectionBackColor = selectionBack;
			style.SelectionForeColor = selectionFore;
		};
	}

	private static Action Keep(Color value, Action<Color> set)
	{
		return delegate
		{
			set(value);
		};
	}

	private static Action Capture(Control control)
	{
		Action colors = CaptureColors(control, control is UpDownBase || control is DateTimePicker);
		Button button = control as Button;
		if (button == null)
		{
			ComboBox comboBox = control as ComboBox;
			if (comboBox == null)
			{
				CheckBox checkBox = control as CheckBox;
				if (checkBox == null)
				{
					RadioButton radioButton = control as RadioButton;
					if (radioButton == null)
					{
						ListView listView = control as ListView;
						if (listView == null)
						{
							TabControl tabControl = control as TabControl;
							if (tabControl == null)
							{
								TabPage tabPage = control as TabPage;
								if (tabPage == null)
								{
									PropertyGrid propertyGrid = control as PropertyGrid;
									if (propertyGrid == null)
									{
										DataGridView dataGridView = control as DataGridView;
										if (dataGridView != null)
										{
											bool headersVisualStyles = dataGridView.EnableHeadersVisualStyles;
											Color background = dataGridView.BackgroundColor;
											Color gridColor = dataGridView.GridColor;
											Action cells = CaptureStyle(dataGridView.DefaultCellStyle);
											Action columnHeaders = CaptureStyle(dataGridView.ColumnHeadersDefaultCellStyle);
											Action rowHeaders = CaptureStyle(dataGridView.RowHeadersDefaultCellStyle);
											return delegate
											{
												dataGridView.CellPainting -= DataGridView_CellPainting;
												colors();
												dataGridView.BackgroundColor = background;
												dataGridView.GridColor = gridColor;
												cells();
												columnHeaders();
												rowHeaders();
												dataGridView.EnableHeadersVisualStyles = headersVisualStyles;
											};
										}
										return colors;
									}
									Action[] values = new Action[15]
									{
										Keep(propertyGrid.CategoryForeColor, delegate(Color v)
										{
											propertyGrid.CategoryForeColor = v;
										}),
										Keep(propertyGrid.CategorySplitterColor, delegate(Color v)
										{
											propertyGrid.CategorySplitterColor = v;
										}),
										Keep(propertyGrid.CommandsActiveLinkColor, delegate(Color v)
										{
											propertyGrid.CommandsActiveLinkColor = v;
										}),
										Keep(propertyGrid.CommandsDisabledLinkColor, delegate(Color v)
										{
											propertyGrid.CommandsDisabledLinkColor = v;
										}),
										Keep(propertyGrid.CommandsLinkColor, delegate(Color v)
										{
											propertyGrid.CommandsLinkColor = v;
										}),
										Keep(propertyGrid.CommandsBackColor, delegate(Color v)
										{
											propertyGrid.CommandsBackColor = v;
										}),
										Keep(propertyGrid.CommandsBorderColor, delegate(Color v)
										{
											propertyGrid.CommandsBorderColor = v;
										}),
										Keep(propertyGrid.CommandsForeColor, delegate(Color v)
										{
											propertyGrid.CommandsForeColor = v;
										}),
										Keep(propertyGrid.DisabledItemForeColor, delegate(Color v)
										{
											propertyGrid.DisabledItemForeColor = v;
										}),
										Keep(propertyGrid.LineColor, delegate(Color v)
										{
											propertyGrid.LineColor = v;
										}),
										Keep(propertyGrid.SelectedItemWithFocusBackColor, delegate(Color v)
										{
											propertyGrid.SelectedItemWithFocusBackColor = v;
										}),
										Keep(propertyGrid.SelectedItemWithFocusForeColor, delegate(Color v)
										{
											propertyGrid.SelectedItemWithFocusForeColor = v;
										}),
										Keep(propertyGrid.ViewBackColor, delegate(Color v)
										{
											propertyGrid.ViewBackColor = v;
										}),
										Keep(propertyGrid.ViewBorderColor, delegate(Color v)
										{
											propertyGrid.ViewBorderColor = v;
										}),
										Keep(propertyGrid.ViewForeColor, delegate(Color v)
										{
											propertyGrid.ViewForeColor = v;
										})
									};
									return delegate
									{
										colors();
										Action[] array = values;
										for (int i = 0; i < array.Length; i++)
										{
											array[i]();
										}
									};
								}
								bool useVisualStyleBackColor = tabPage.UseVisualStyleBackColor;
								BorderStyle borderStyle = tabPage.BorderStyle;
								return delegate
								{
									colors();
									tabPage.BorderStyle = borderStyle;
									tabPage.UseVisualStyleBackColor = useVisualStyleBackColor;
								};
							}
							TabDrawMode drawMode = tabControl.DrawMode;
							return delegate
							{
								tabControl.DrawItem -= TabControl_DrawItem;
								colors();
								tabControl.DrawMode = drawMode;
							};
						}
						bool ownerDraw = listView.OwnerDraw;
						return delegate
						{
							listView.DrawColumnHeader -= ListView_DrawColumnHeader;
							listView.DrawSubItem -= ListView_DrawSubItem;
							colors();
							listView.OwnerDraw = ownerDraw;
						};
					}
					FlatStyle flatStyle = radioButton.FlatStyle;
					return delegate
					{
						radioButton.Paint -= RadioButton_DrawItem;
						colors();
						radioButton.FlatStyle = flatStyle;
					};
				}
				FlatStyle flatStyle2 = checkBox.FlatStyle;
				return delegate
				{
					checkBox.Paint -= CheckBox_DrawItem;
					checkBox.Paint -= CheckBox_DrawButtonItem;
					checkBox.MouseEnter -= Button_MouseEnter;
					checkBox.MouseLeave -= Button_MouseLeave;
					colors();
					checkBox.FlatStyle = flatStyle2;
				};
			}
			FlatStyle flatStyle3 = comboBox.FlatStyle;
			DrawMode drawMode2 = comboBox.DrawMode;
			return delegate
			{
				comboBox.DrawItem -= ComboBox_DrawItem;
				comboBox.SizeChanged -= ComboBox_SizeChanged;
				colors();
				comboBox.FlatStyle = flatStyle3;
				comboBox.DrawMode = drawMode2;
			};
		}
		FlatStyle flatStyle4 = button.FlatStyle;
		Color border = button.FlatAppearance.BorderColor;
		Color mouseOver = button.FlatAppearance.MouseOverBackColor;
		return delegate
		{
			button.MouseEnter -= Button_MouseEnter;
			button.MouseLeave -= Button_MouseLeave;
			colors();
			button.FlatStyle = flatStyle4;
			button.FlatAppearance.BorderColor = border;
			button.FlatAppearance.MouseOverBackColor = mouseOver;
		};
	}

	private void Unstyle(Control control)
	{
		Restore(control);
		if (control is IThemeApplicable themeApplicable)
		{
			themeApplicable.ApplyTheme(this);
		}
		if (control.IsHandleCreated && !(control is ProgressBar))
		{
			SetWindowTheme(control.Handle, null, null);
			control.Invalidate(invalidateChildren: true);
		}
		OnAfterApplyToControl?.Invoke(control, this);
	}

	private void ApplyCommon(Control control)
	{
		if (control is IThemeApplicable themeApplicable)
		{
			themeApplicable.ApplyTheme(this);
		}
		if (control.IsHandleCreated)
		{
			SetControlWindowTheme(control);
			return;
		}
		control.HandleCreated -= Control_HandleCreated;
		control.HandleCreated += Control_HandleCreated;
	}

	private static void Control_HandleCreated(object sender, EventArgs e)
	{
		if (sender is Control controlWindowTheme)
		{
			SetControlWindowTheme(controlWindowTheme);
		}
	}

	private static void SetControlWindowTheme(Control control)
	{
		if (Current.StylesControls && !(control is ProgressBar))
		{
			SetWindowTheme(control.Handle, Current.WindowTitleBarFallbackToImmersiveDarkMode ? "DarkMode_Explorer" : "Explorer", null);
		}
	}

	private static void CurrentColorsChanged()
	{
		UpdateDrawResources();
		OnCurrentChanged?.Invoke();
	}

	private static void UpdateDrawResources()
	{
		IDisposable[] obj = new IDisposable[7] { BackgroundBrush, ForegroundBrush, SelectedBackBrush, SelectedForeBrush, SelectedForePen, ForegroundPen, LinePen };
		BackgroundBrush = new SolidBrush(current.BackgroundColor);
		ForegroundBrush = new SolidBrush(current.ForegroundColor);
		SelectedBackBrush = new SolidBrush(current.SelectedBackgroundColor);
		SelectedForeBrush = new SolidBrush(current.SelectedForegroundColor);
		SelectedForePen = new Pen(current.SelectedForegroundColor, 2f);
		ForegroundPen = new Pen(current.ForegroundColor, 2f);
		LinePen = new Pen(current.LineColor, 2f);
		IDisposable[] array = obj;
		for (int i = 0; i < array.Length; i++)
		{
			array[i]?.Dispose();
		}
	}

	public Bitmap GetBitmapFromImage(Image image, Size size, bool invertForDarkTheme = true)
	{
		Bitmap bitmap = new Bitmap(image, size);
		if (invertForDarkTheme && WindowTitleBarFallbackToImmersiveDarkMode)
		{
			for (int i = 0; i <= bitmap.Height - 1; i++)
			{
				for (int j = 0; j <= bitmap.Width - 1; j++)
				{
					Color pixel = bitmap.GetPixel(j, i);
					pixel = Color.FromArgb(pixel.A, 255 - pixel.R, 255 - pixel.G, 255 - pixel.B);
					bitmap.SetPixel(j, i, pixel);
				}
			}
		}
		return bitmap;
	}

	private static void Button_MouseEnter(object sender, EventArgs e)
	{
		if (sender is Button button)
		{
			button.ForeColor = Current.SelectedForegroundColor;
		}
		if (sender is CheckBox checkBox)
		{
			checkBox.BackColor = Current.SelectedBackgroundColor;
			checkBox.ForeColor = Current.SelectedForegroundColor;
		}
	}

	private static void Button_MouseLeave(object sender, EventArgs e)
	{
		if (sender is Button button)
		{
			button.ForeColor = Current.ForegroundColor;
		}
		if (sender is CheckBox checkBox)
		{
			checkBox.BackColor = Current.BackgroundColor;
			checkBox.ForeColor = Current.ForegroundColor;
		}
	}

	private static void ComboBox_SizeChanged(object sender, EventArgs e)
	{
		if (sender is ComboBox comboBox)
		{
			comboBox.Invalidate(invalidateChildren: true);
		}
	}

	private static void ComboBox_DrawItem(object sender, DrawItemEventArgs e)
	{
		if (e.Index >= 0 && sender is ComboBox comboBox)
		{
			bool flag = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
			e.Graphics.FillRectangle(flag ? SelectedBackBrush : BackgroundBrush, e.Bounds);
			e.Graphics.DrawString(comboBox.GetItemText(comboBox.Items[e.Index]), e.Font, flag ? SelectedForeBrush : ForegroundBrush, e.Bounds);
			e.DrawFocusRectangle();
		}
	}

	private static void DataGridView_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
	{
		if (!IsThemedCheckboxEnabled || !(sender is DataGridView dataGridView) || e.RowIndex < 0 || e.ColumnIndex < 0 || !(dataGridView.Columns[e.ColumnIndex] is DataGridViewCheckBoxColumn))
		{
			return;
		}
		e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.ContentForeground);
		int num2;
		if (!(e.FormattedValue is CheckState checkState))
		{
			object formattedValue = e.FormattedValue;
			bool flag = default(bool);
			int num;
			if (formattedValue is bool)
			{
				flag = (bool)formattedValue;
				num = 1;
			}
			else
			{
				num = 0;
			}
			num2 = ((((uint)num & (flag ? 1u : 0u)) != 0) ? 1 : 0);
		}
		else
		{
			num2 = (int)checkState;
		}
		CheckState state = (CheckState)num2;
		int num3 = 13 * DpiOf(dataGridView) / 96;
		Rectangle box = new Rectangle(e.CellBounds.Left + (e.CellBounds.Width - num3) / 2, e.CellBounds.Top + (e.CellBounds.Height - num3) / 2, num3, num3);
		ThemeDraw.DrawCheckBox(e.Graphics, box, state, Current);
		e.Handled = true;
	}

	private static void CheckBox_DrawItem(object sender, PaintEventArgs e)
	{
		if (!(sender is CheckBox checkBox))
		{
			return;
		}
		e.Graphics.Clear(checkBox.BackColor);
		CheckBoxState checkBoxState = GetCheckBoxState(checkBox);
		Size glyphSize = CheckBoxRenderer.GetGlyphSize(e.Graphics, checkBoxState);
		Rectangle rectangle = new Rectangle(0, (checkBox.Height - glyphSize.Height) / 2, glyphSize.Width, glyphSize.Height);
		e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
		if (IsThemedCheckboxEnabled && checkBox.Checked)
		{
			e.Graphics.FillRectangle(SelectedBackBrush, rectangle);
			ControlPaint.DrawBorder(e.Graphics, rectangle, Current.StrongLineColor, ButtonBorderStyle.Solid);
			if (checkBox.CheckState == CheckState.Checked)
			{
				int num = Math.Min(rectangle.Height, rectangle.Width) / 3;
				e.Graphics.DrawLines(SelectedForePen, new Point[3]
				{
					new Point(rectangle.Left + num, rectangle.Top + rectangle.Height / 2),
					new Point(rectangle.Left + rectangle.Width / 2 - 1, rectangle.Bottom - num),
					new Point(rectangle.Right - num, rectangle.Top + num)
				});
			}
			else if (checkBox.CheckState == CheckState.Indeterminate)
			{
				int num2 = Math.Min(rectangle.Height, rectangle.Width) / 3;
				e.Graphics.DrawLines(SelectedForePen, new Point[2]
				{
					new Point(rectangle.Left + num2, rectangle.Top + rectangle.Height / 2),
					new Point(rectangle.Right - num2, rectangle.Top + rectangle.Height / 2)
				});
			}
		}
		else
		{
			CheckBoxRenderer.DrawCheckBox(e.Graphics, rectangle.Location, checkBoxState);
		}
		TextRenderer.DrawText(bounds: new Rectangle(glyphSize.Width, 0, checkBox.Width - glyphSize.Width, checkBox.Height), dc: e.Graphics, text: checkBox.Text, font: checkBox.Font, foreColor: checkBox.Enabled ? checkBox.ForeColor : Current.DisabledColor, flags: TextFormatFlags.VerticalCenter);
	}

	private static void CheckBox_DrawButtonItem(object sender, PaintEventArgs e)
	{
		if (sender is CheckBox checkBox)
		{
			e.Graphics.Clear(checkBox.Checked ? Current.SelectedBackgroundColor : checkBox.BackColor);
			TextRenderer.DrawText(e.Graphics, checkBox.Text, checkBox.Font, e.ClipRectangle, checkBox.Checked ? Current.SelectedForegroundColor : checkBox.ForeColor, GetTextAlignment(checkBox.TextAlign));
		}
	}

	private static void RadioButton_DrawItem(object sender, PaintEventArgs e)
	{
		if (sender is RadioButton radioButton)
		{
			e.Graphics.Clear(radioButton.BackColor);
			Size glyphSize = CheckBoxRenderer.GetGlyphSize(e.Graphics, CheckBoxState.MixedNormal);
			Rectangle rectangle = new Rectangle(0, (radioButton.Height - glyphSize.Height) / 2, glyphSize.Width, glyphSize.Height);
			if (IsThemedRadioButtonEnabled && radioButton.Checked)
			{
				e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
				e.Graphics.FillEllipse(SelectedBackBrush, rectangle);
				int num = Math.Min(rectangle.Height, rectangle.Width) / 3;
				rectangle.Inflate(-num, -num);
				e.Graphics.FillEllipse(SelectedForeBrush, rectangle);
			}
			else
			{
				ControlPaint.DrawRadioButton(e.Graphics, rectangle, ButtonState.Normal);
			}
			TextRenderer.DrawText(bounds: new Rectangle(glyphSize.Width, 0, radioButton.Width - glyphSize.Width, radioButton.Height), dc: e.Graphics, text: radioButton.Text, font: radioButton.Font, foreColor: radioButton.Enabled ? radioButton.ForeColor : Current.DisabledColor, flags: TextFormatFlags.VerticalCenter);
		}
	}

	private static void ListView_DrawColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
	{
		e.Graphics.FillRectangle(BackgroundBrush, e.Bounds);
		e.Graphics.DrawString(e.Header.Text, e.Font, ForegroundBrush, e.Bounds);
	}

	private static void ListView_DrawSubItem(object sender, DrawListViewSubItemEventArgs e)
	{
		if (!(sender is ListView listView))
		{
			return;
		}
		if (listView.Tag is string value && "sergiye.Common.Theme.SkipThemeSubItems".Equals(value))
		{
			e.DrawDefault = true;
			return;
		}
		Color foreColor = e.Item.ForeColor;
		if (e.Item.Selected)
		{
			if (e.ColumnIndex == 0 || listView.FullRowSelect)
			{
				e.Graphics.FillRectangle(SelectedBackBrush, e.Bounds);
				foreColor = Current.SelectedForegroundColor;
			}
		}
		else
		{
			e.DrawBackground();
		}
		bool flag = listView.CheckBoxes && e.Item.Checked;
		Rectangle rectangle = new Rectangle(e.Bounds.X, e.Bounds.Y + (e.Bounds.Height - 16) / 2, 16, 16);
		Rectangle bounds = (listView.CheckBoxes ? new Rectangle(e.Bounds.X + 20, e.Bounds.Y, e.Bounds.Width - 20, e.Bounds.Height) : e.Bounds);
		if (listView.CheckBoxes && e.ColumnIndex == 0)
		{
			if (IsThemedCheckboxEnabled && flag)
			{
				e.Graphics.Clear(listView.BackColor);
				e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
				e.Graphics.FillRectangle(SelectedBackBrush, rectangle);
				int num = Math.Min(rectangle.Height, rectangle.Width) / 3;
				e.Graphics.DrawLines(SelectedForePen, new Point[3]
				{
					new Point(rectangle.Left + num, rectangle.Top + rectangle.Height / 2),
					new Point(rectangle.Left + rectangle.Width / 2 - 1, rectangle.Bottom - num),
					new Point(rectangle.Right - num, rectangle.Top + num)
				});
			}
			else
			{
				ControlPaint.DrawCheckBox(e.Graphics, rectangle, flag ? ButtonState.Checked : ButtonState.Normal);
			}
		}
		TextFormatFlags textAlignment = GetTextAlignment(listView, e.ColumnIndex);
		TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.SubItem.Font, bounds, foreColor, textAlignment);
	}

	private static void TabControl_DrawItem(object sender, DrawItemEventArgs e)
	{
		if (sender is TabControl tabControl)
		{
			TabPage tabPage = tabControl.TabPages[e.Index];
			e.Graphics.FillRectangle(BackgroundBrush, e.Bounds);
			Rectangle bounds = e.Bounds;
			int y = ((e.State != DrawItemState.Selected) ? 1 : (-2));
			bounds.Offset(1, y);
			TextRenderer.DrawText(e.Graphics, tabPage.Text, e.Font, bounds, Current.ForegroundColor);
		}
	}

	private static TextFormatFlags GetTextAlignment(ListView lstView, int colIndex)
	{
		TextFormatFlags textFormatFlags = ((lstView.View != View.Tile) ? TextFormatFlags.VerticalCenter : ((colIndex != 0) ? TextFormatFlags.Bottom : TextFormatFlags.Default));
		if (lstView.View == View.Details)
		{
			textFormatFlags |= TextFormatFlags.LeftAndRightPadding;
		}
		if (lstView.Columns[colIndex].TextAlign != HorizontalAlignment.Left)
		{
			textFormatFlags = (TextFormatFlags)((int)textFormatFlags | (int)(lstView.Columns[colIndex].TextAlign ^ (HorizontalAlignment)3));
		}
		return textFormatFlags;
	}

	private static TextFormatFlags GetTextAlignment(System.Drawing.ContentAlignment alignment)
	{
		return alignment switch
		{
			System.Drawing.ContentAlignment.BottomCenter => TextFormatFlags.Bottom | TextFormatFlags.HorizontalCenter, 
			System.Drawing.ContentAlignment.BottomLeft => TextFormatFlags.Bottom, 
			System.Drawing.ContentAlignment.BottomRight => TextFormatFlags.Bottom | TextFormatFlags.Right, 
			System.Drawing.ContentAlignment.MiddleCenter => TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter, 
			System.Drawing.ContentAlignment.MiddleLeft => TextFormatFlags.VerticalCenter, 
			System.Drawing.ContentAlignment.MiddleRight => TextFormatFlags.Right | TextFormatFlags.VerticalCenter, 
			System.Drawing.ContentAlignment.TopCenter => TextFormatFlags.HorizontalCenter, 
			System.Drawing.ContentAlignment.TopLeft => TextFormatFlags.Default, 
			System.Drawing.ContentAlignment.TopRight => TextFormatFlags.Right, 
			_ => TextFormatFlags.Default, 
		};
	}

	private static CheckBoxState GetCheckBoxState(CheckBox checkBox)
	{
		bool enabled = checkBox.Enabled;
		bool capture = checkBox.Capture;
		bool flag = checkBox.ClientRectangle.Contains(checkBox.PointToClient(Cursor.Position));
		switch (checkBox.CheckState)
		{
		case CheckState.Unchecked:
			if (!enabled)
			{
				return CheckBoxState.UncheckedDisabled;
			}
			if (capture)
			{
				return CheckBoxState.UncheckedPressed;
			}
			if (!flag)
			{
				return CheckBoxState.UncheckedNormal;
			}
			return CheckBoxState.UncheckedHot;
		case CheckState.Checked:
			if (!enabled)
			{
				return CheckBoxState.CheckedDisabled;
			}
			if (capture)
			{
				return CheckBoxState.CheckedPressed;
			}
			if (!flag)
			{
				return CheckBoxState.CheckedNormal;
			}
			return CheckBoxState.CheckedHot;
		case CheckState.Indeterminate:
			if (!enabled)
			{
				return CheckBoxState.MixedDisabled;
			}
			if (capture)
			{
				return CheckBoxState.MixedPressed;
			}
			if (!flag)
			{
				return CheckBoxState.MixedNormal;
			}
			return CheckBoxState.MixedHot;
		default:
			return CheckBoxState.UncheckedNormal;
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

	[DllImport("uxtheme.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
	private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);
}
