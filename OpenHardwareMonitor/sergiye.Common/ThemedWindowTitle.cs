using System;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace sergiye.Common;

public sealed class ThemedWindowTitle : NativeWindow
{
	private struct Rect
	{
		public int Left;

		public int Top;

		public int Right;

		public int Bottom;
	}

	private struct Margins
	{
		public int Left;

		public int Right;

		public int Top;

		public int Bottom;
	}

	private struct NcCalcSizeParams
	{
		public Rect Proposed;

		public Rect Source;

		public Rect Destination;

		public IntPtr Position;
	}

	private struct TrackMouseEventInfo
	{
		public int Size;

		public uint Flags;

		public IntPtr Window;

		public uint HoverTime;
	}

	private struct DevMode
	{
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string DeviceName;

		public short SpecVersion;

		public short DriverVersion;

		public short Size;

		public short DriverExtra;

		public int Fields;

		public int PositionX;

		public int PositionY;

		public int DisplayOrientation;

		public int DisplayFixedOutput;

		public short Color;

		public short Duplex;

		public short YResolution;

		public short TTOption;

		public short Collate;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string FormName;

		public short LogPixels;

		public int BitsPerPel;

		public int PelsWidth;

		public int PelsHeight;

		public int DisplayFlags;

		public int DisplayFrequency;

		public int IcmMethod;

		public int IcmIntent;

		public int MediaType;

		public int DitherType;

		public int Reserved1;

		public int Reserved2;

		public int PanningWidth;

		public int PanningHeight;
	}

	private const int WM_NCCALCSIZE = 131;

	private const int WM_NCHITTEST = 132;

	private const int WM_NCACTIVATE = 134;

	private const int WM_WINDOWPOSCHANGED = 71;

	private const int WM_NCMOUSEMOVE = 160;

	private const int WM_NCLBUTTONDOWN = 161;

	private const int WM_NCLBUTTONUP = 162;

	private const int WM_NCLBUTTONDBLCLK = 163;

	private const int WM_NCMOUSELEAVE = 674;

	private const int WM_LBUTTONUP = 514;

	private const int WM_CAPTURECHANGED = 533;

	private const int WM_SYSCOMMAND = 274;

	private const int SC_MINIMIZE = 61472;

	private const int SC_MAXIMIZE = 61488;

	private const int SC_RESTORE = 61728;

	private const int SC_CLOSE = 61536;

	private const int HTCLIENT = 1;

	private const int HTCAPTION = 2;

	private const int HTSYSMENU = 3;

	private const int HTTOP = 12;

	private const int HTTOPLEFT = 13;

	private const int HTTOPRIGHT = 14;

	private const int SM_CYCAPTION = 4;

	private const int SM_CYSIZEFRAME = 33;

	private const int SM_CXPADDEDBORDER = 92;

	private const int DWMWA_CAPTION_BUTTON_BOUNDS = 5;

	private const int DWMWA_CAPTION_COLOR = 35;

	private const uint SWP_NOSIZE = 1u;

	private const uint SWP_NOMOVE = 2u;

	private const uint SWP_NOZORDER = 4u;

	private const uint SWP_NOACTIVATE = 16u;

	private const uint SWP_FRAMECHANGED = 32u;

	private const uint TME_LEAVE = 2u;

	private const uint TME_NONCLIENT = 16u;

	private static readonly FieldInfo RestoredBoundsSpecified = typeof(Form).GetField("restoredWindowBoundsSpecified", BindingFlags.Instance | BindingFlags.NonPublic) ?? typeof(Form).GetField("_restoredWindowBoundsSpecified", BindingFlags.Instance | BindingFlags.NonPublic);

	private readonly Form form;

	private readonly ThemedTitleBar bar;

	private readonly bool supported;

	private readonly bool shiftContent;

	private int shifted;

	private bool loaded;

	private WindowTitleStyle style;

	private int margin = -1;

	private bool queued;

	private Timer settleTimer;

	private int settleTries;

	private bool tracking;

	private bool normalSeen;

	private bool zoomedFromNormal;

	public static bool IsSupported
	{
		get
		{
			try
			{
				GetDpiForSystem();
				bool enabled;
				return DwmIsCompositionEnabled(out enabled) == 0 && enabled && !SystemInformation.HighContrast;
			}
			catch (EntryPointNotFoundException)
			{
				return false;
			}
			catch (DllNotFoundException)
			{
				return false;
			}
		}
	}

	public ThemedTitleBar Bar => bar;

	public WindowTitleStyle Style
	{
		get
		{
			return style;
		}
		set
		{
			if (style != value)
			{
				style = value;
				Apply();
				RefreshCaption();
			}
		}
	}

	private bool Active
	{
		get
		{
			if (supported && style != WindowTitleStyle.Standard)
			{
				return Theme.Current.StylesControls;
			}
			return false;
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern bool DwmDefWindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, out IntPtr result);

	[DllImport("dwmapi.dll")]
	private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Rect value, int size);

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

	[DllImport("dwmapi.dll")]
	private static extern int DwmIsCompositionEnabled(out bool enabled);

	[DllImport("user32.dll")]
	private static extern IntPtr DefWindowProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern int GetSystemMetricsForDpi(int index, uint dpi);

	[DllImport("user32.dll")]
	private static extern uint GetDpiForSystem();

	[DllImport("user32.dll")]
	private static extern bool IsZoomed(IntPtr hwnd);

	[DllImport("user32.dll")]
	private static extern bool IsIconic(IntPtr hwnd);

	[DllImport("user32.dll")]
	private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

	[DllImport("user32.dll")]
	private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern bool TrackMouseEvent(ref TrackMouseEventInfo info);

	[DllImport("user32.dll")]
	private static extern IntPtr GetDC(IntPtr hwnd);

	[DllImport("user32.dll")]
	private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

	[DllImport("gdi32.dll")]
	private static extern int GetDeviceCaps(IntPtr dc, int index);

	[DllImport("user32.dll", CharSet = CharSet.Ansi)]
	private static extern bool EnumDisplaySettings(string deviceName, int modeNumber, ref DevMode mode);

	private ThemedWindowTitle(Form form, MenuStrip menu, WindowTitleStyle style, bool shiftContent)
	{
		ThemedWindowTitle themedWindowTitle = this;
		this.form = form;
		this.style = style;
		this.shiftContent = shiftContent;
		supported = IsSupported;
		bar = new ThemedTitleBar(menu)
		{
			Text = form.Text
		};
		form.Controls.Add(bar);
		bar.SendToBack();
		form.Load += delegate
		{
			themedWindowTitle.loaded = true;
			themedWindowTitle.ShiftContent();
		};
		form.HandleCreated += delegate
		{
			themedWindowTitle.Assign();
		};
		form.HandleDestroyed += delegate
		{
			themedWindowTitle.ReleaseHandle();
		};
		form.SizeChanged += delegate
		{
			themedWindowTitle.UpdateSoon();
		};
		form.DpiChanged += delegate
		{
			themedWindowTitle.UpdateSoon();
		};
		form.Shown += delegate
		{
			themedWindowTitle.UpdateSoon();
		};
		form.ResizeEnd += delegate
		{
			themedWindowTitle.UpdateSoon();
		};
		form.TextChanged += delegate
		{
			themedWindowTitle.bar.Text = form.Text;
		};
		form.Activated += delegate
		{
			themedWindowTitle.bar.WindowActive = true;
		};
		form.Deactivate += delegate
		{
			themedWindowTitle.bar.WindowActive = false;
		};
		Theme.OnCurrentChanged = (Action)Delegate.Combine(Theme.OnCurrentChanged, new Action(OnThemeChanged));
		form.Disposed += delegate
		{
			Theme.OnCurrentChanged = (Action)Delegate.Remove(Theme.OnCurrentChanged, new Action(themedWindowTitle.OnThemeChanged));
		};
		if (form.IsHandleCreated)
		{
			Assign();
		}
		else
		{
			bar.CaptionMode = Active;
		}
	}

	public static ThemedWindowTitle Attach(Form form, MenuStrip menu, WindowTitleStyle style, bool shiftContent = false)
	{
		return new ThemedWindowTitle(form, menu, style, shiftContent);
	}

	private void Assign()
	{
		if (base.Handle == IntPtr.Zero)
		{
			AssignHandle(form.Handle);
		}
		bar.SendToBack();
		Apply();
	}

	private void ShiftContent()
	{
		if (!loaded && shifted == 0)
		{
			return;
		}
		int num = ((shiftContent && Active) ? bar.Height : 0);
		int num2 = num - shifted;
		if (num2 == 0)
		{
			return;
		}
		shifted = num;
		form.SuspendLayout();
		foreach (Control control in form.Controls)
		{
			if (control != bar && control.Dock == DockStyle.None)
			{
				bool num3 = (control.Anchor & AnchorStyles.Top) != 0;
				bool flag = (control.Anchor & AnchorStyles.Bottom) != 0;
				if (num3 && flag)
				{
					control.SetBounds(control.Left, control.Top + num2, control.Width, Math.Max(0, control.Height - num2));
				}
				else if (!flag)
				{
					control.Top += num2;
				}
			}
		}
		form.ResumeLayout();
	}

	private void OnThemeChanged()
	{
		if (form.IsHandleCreated && !form.IsDisposed)
		{
			Apply();
			RefreshCaption();
		}
	}

	private void RefreshCaption()
	{
		if (!OSHelper.IsWindows11OrGreater && form.IsHandleCreated)
		{
			bool flag = Form.ActiveForm == form;
			SendMessage(form.Handle, 134, flag ? IntPtr.Zero : ((IntPtr)1), IntPtr.Zero);
			SendMessage(form.Handle, 134, flag ? ((IntPtr)1) : IntPtr.Zero, IntPtr.Zero);
		}
	}

	private void Apply()
	{
		bar.CaptionMode = Active;
		if (!form.IsHandleCreated)
		{
			return;
		}
		margin = -1;
		if (!Active)
		{
			bar.OwnButtons = false;
			Extend(0);
			ShiftContent();
		}
		else
		{
			Color backgroundColor = Theme.Current.BackgroundColor;
			int value = ColorTranslator.ToWin32(backgroundColor);
			if (OSHelper.IsWindows11OrGreater && DwmSetWindowAttribute(form.Handle, 35, ref value, 4) == 0)
			{
				bar.SetThemeCaption(backgroundColor);
			}
			else if (style == WindowTitleStyle.ThemeColors)
			{
				bar.SetThemeCaption(backgroundColor);
			}
			else
			{
				SetSystemCaption();
			}
			bar.OwnButtons = !OSHelper.IsWindows11OrGreater && style == WindowTitleStyle.ThemeColors;
		}
		SetWindowPos(form.Handle, IntPtr.Zero, 0, 0, 0, 0, 55u);
		Update();
	}

	private void SetSystemCaption()
	{
		int num = 0;
		int num2 = 0;
		using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\DWM"))
		{
			if (registryKey != null)
			{
				num = ((registryKey.GetValue("ColorPrevalence") is int num3) ? num3 : 0);
				num2 = ((registryKey.GetValue("AccentColor") is int num4) ? num4 : 0);
			}
		}
		bool isDark = Theme.Current.IsDark;
		Color inactive = (isDark ? Color.FromArgb(43, 43, 43) : Color.White);
		if (num == 1 && num2 != 0)
		{
			bar.SetSystemCaption(Color.FromArgb(num2 & 0xFF, (num2 >> 8) & 0xFF, (num2 >> 16) & 0xFF), inactive);
		}
		else if (isDark)
		{
			bar.SetSystemCaption(Color.Black, inactive);
		}
		else
		{
			bar.SetSystemCaption(Color.White, Color.White);
		}
	}

	private void Settle(bool stale)
	{
		if (!stale)
		{
			settleTries = 0;
			settleTimer?.Stop();
			return;
		}
		if (settleTries++ >= 20)
		{
			settleTimer?.Stop();
			return;
		}
		if (settleTimer == null)
		{
			settleTimer = new Timer
			{
				Interval = 50
			};
			settleTimer.Tick += delegate
			{
				Update();
			};
			form.Disposed += delegate
			{
				settleTimer.Dispose();
			};
		}
		settleTimer.Start();
	}

	private void UpdateSoon()
	{
		Update();
		if (Active && !queued && form.IsHandleCreated)
		{
			queued = true;
			form.BeginInvoke((MethodInvoker)delegate
			{
				queued = false;
				Update();
			});
		}
	}

	private void Update()
	{
		if (!Active || !form.IsHandleCreated)
		{
			return;
		}
		int num = Theme.DpiOf(form);
		Point point = form.PointToScreen(Point.Empty);
		int num2 = point.Y - form.Bounds.Top;
		int num3 = point.X - form.Bounds.Left;
		double num4 = MonitorStretch();
		bool stale = false;
		int num5;
		int val;
		Rect value;
		if (bar.OwnButtons)
		{
			num5 = GetSystemMetricsForDpi(4, (uint)num) + Frame(num);
			val = bar.OwnButtonsWidth;
		}
		else if (DwmGetWindowAttribute(form.Handle, 5, out value, Marshal.SizeOf(typeof(Rect))) == 0 && value.Right > value.Left)
		{
			int num6 = value.Right - value.Left;
			int num7 = value.Bottom;
			double num8 = PhysicalScale();
			if (num8 > 1.0 && (double)num7 > (double)(GetSystemMetricsForDpi(4, (uint)num) + Frame(num)) * 1.25)
			{
				num6 = (int)Math.Round((double)num6 / num8);
				num7 = (int)Math.Round((double)num7 / num8);
			}
			if (num4 > 1.01)
			{
				int num9 = GetSystemMetricsForDpi(4, (uint)num) + Frame(num);
				if (Math.Abs((double)num7 - (double)num9 / num4) < (double)Math.Abs(num7 - num9))
				{
					num6 = (int)Math.Round((double)num6 * num4);
					num7 = (int)Math.Round((double)num7 * num4);
				}
			}
			stale = value.Right > form.Width + 2;
			num5 = num7 - num2;
			val = form.ClientSize.Width + num3 - value.Right + num6;
		}
		else
		{
			num5 = GetSystemMetricsForDpi(4, (uint)num) + Frame(num);
			val = 138 * num / 96;
		}
		if (num4 > 1.01)
		{
			num5 = (int)Math.Round(Math.Ceiling((double)num5 / num4 - 0.01) * num4);
		}
		bar.SetCaption(Math.Max(num5, 1), Math.Max(val, 0), IsZoomed(form.Handle) ? Frame(num) : 0);
		Extend(bar.Height + ((num4 > 1.01) ? 4 : 0));
		Settle(stale);
		ShiftContent();
	}

	private double MonitorStretch()
	{
		try
		{
			Screen screen = Screen.FromControl(form);
			DevMode mode = new DevMode
			{
				Size = (short)Marshal.SizeOf(typeof(DevMode))
			};
			if (!EnumDisplaySettings(screen.DeviceName, -1, ref mode) || mode.PelsWidth <= 0)
			{
				return 1.0;
			}
			return (screen.Bounds.Width > mode.PelsWidth) ? ((double)screen.Bounds.Width / (double)mode.PelsWidth) : 1.0;
		}
		catch (Exception ex) when (ex is EntryPointNotFoundException || ex is DllNotFoundException || ex is ArgumentException)
		{
			return 1.0;
		}
	}

	private static double PhysicalScale()
	{
		IntPtr dC = GetDC(IntPtr.Zero);
		try
		{
			int deviceCaps = GetDeviceCaps(dC, 8);
			int deviceCaps2 = GetDeviceCaps(dC, 118);
			return (deviceCaps > 0 && deviceCaps2 > deviceCaps) ? ((double)deviceCaps2 / (double)deviceCaps) : 1.0;
		}
		finally
		{
			ReleaseDC(IntPtr.Zero, dC);
		}
	}

	private static int Frame(int dpi)
	{
		return GetSystemMetricsForDpi(33, (uint)dpi) + GetSystemMetricsForDpi(92, (uint)dpi);
	}

	private void Extend(int top)
	{
		if (margin != top)
		{
			margin = top;
			Margins margins = new Margins
			{
				Top = top
			};
			DwmExtendFrameIntoClientArea(form.Handle, ref margins);
		}
	}

	protected override void WndProc(ref Message m)
	{
		if (!Active || !Process(ref m))
		{
			base.WndProc(ref m);
		}
	}

	private bool Process(ref Message m)
	{
		if (m.Msg == 71)
		{
			TrackState(IsZoomed(m.HWnd), IsIconic(m.HWnd));
		}
		if (bar.OwnButtons)
		{
			TrackButtons(ref m);
			if (ClickButtons(ref m))
			{
				return true;
			}
		}
		if (!bar.OwnButtons && DwmDefWindowProc(m.HWnd, m.Msg, m.WParam, m.LParam, out var result))
		{
			m.Result = result;
			return true;
		}
		if (m.Msg == 131 && m.WParam != IntPtr.Zero)
		{
			int top = ((NcCalcSizeParams)Marshal.PtrToStructure(m.LParam, typeof(NcCalcSizeParams))).Proposed.Top;
			DefWindowProc(m.HWnd, m.Msg, m.WParam, m.LParam);
			NcCalcSizeParams structure = (NcCalcSizeParams)Marshal.PtrToStructure(m.LParam, typeof(NcCalcSizeParams));
			structure.Proposed.Top = top;
			Marshal.StructureToPtr(structure, m.LParam, fDeleteOld: false);
			m.Result = IntPtr.Zero;
			return true;
		}
		if (m.Msg == 132)
		{
			int num = (int)(long)DefWindowProc(m.HWnd, m.Msg, m.WParam, m.LParam);
			if (num == 1)
			{
				num = HitTitle(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF)));
			}
			m.Result = (IntPtr)num;
			return true;
		}
		return false;
	}

	private void TrackState(bool zoomed, bool iconic)
	{
		if (zoomed || iconic)
		{
			zoomedFromNormal |= normalSeen;
			return;
		}
		if (zoomedFromNormal && RestoredBoundsSpecified != null)
		{
			RestoredBoundsSpecified.SetValue(form, BoundsSpecified.None);
		}
		zoomedFromNormal = false;
		normalSeen = true;
	}

	private static bool IsButton(int code)
	{
		if (code != 8 && code != 9)
		{
			return code == 20;
		}
		return true;
	}

	private bool IsEnabled(int code)
	{
		return code switch
		{
			9 => form.MaximizeBox, 
			8 => form.MinimizeBox, 
			_ => true, 
		};
	}

	private void TrackButtons(ref Message m)
	{
		int num = (int)(long)m.WParam;
		switch (m.Msg)
		{
		case 160:
			bar.HotButton = (IsButton(num) ? num : 0);
			if (!tracking)
			{
				TrackMouseEventInfo info = new TrackMouseEventInfo
				{
					Size = Marshal.SizeOf(typeof(TrackMouseEventInfo)),
					Flags = 18u,
					Window = m.HWnd
				};
				tracking = TrackMouseEvent(ref info);
			}
			break;
		case 674:
			tracking = false;
			bar.HotButton = 0;
			bar.PressedButton = 0;
			break;
		case 161:
			if (!IsButton(num))
			{
				bar.PressedButton = 0;
			}
			break;
		case 514:
		case 533:
			bar.PressedButton = 0;
			break;
		}
	}

	private bool ClickButtons(ref Message m)
	{
		int num = (int)(long)m.WParam;
		if (!IsButton(num) || (m.Msg != 161 && m.Msg != 163 && m.Msg != 162))
		{
			return false;
		}
		if (m.Msg == 162)
		{
			if (bar.PressedButton == num && IsEnabled(num))
			{
				int num2 = num switch
				{
					20 => 61536, 
					8 => 61472, 
					_ => IsZoomed(m.HWnd) ? 61728 : 61488, 
				};
				PostMessage(m.HWnd, 274, (IntPtr)num2, IntPtr.Zero);
			}
			bar.PressedButton = 0;
		}
		else
		{
			bar.PressedButton = num;
		}
		m.Result = IntPtr.Zero;
		return true;
	}

	private int HitTitle(Point screen)
	{
		Point point = form.PointToClient(screen);
		if (point.Y < 0 || point.Y >= bar.Height)
		{
			return 1;
		}
		int num = Theme.DpiOf(form);
		if ((form.FormBorderStyle == FormBorderStyle.Sizable || form.FormBorderStyle == FormBorderStyle.SizableToolWindow) && !IsZoomed(form.Handle) && point.Y < 4 * num / 96)
		{
			int num2 = 8 * num / 96;
			if (point.X >= num2)
			{
				if (point.X < form.ClientSize.Width - num2)
				{
					return 12;
				}
				return 14;
			}
			return 13;
		}
		int num3 = bar.ButtonAt(point);
		if (num3 != 0)
		{
			return num3;
		}
		if (!bar.IconBounds.Contains(point))
		{
			return 2;
		}
		return 3;
	}
}
