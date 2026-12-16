using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace sergiye.Common;

public class SplitContainerAdv : SplitContainer
{
	private const int GWL_EXSTYLE = -20;

	private const int WS_EX_COMPOSITED = 33554432;

	private int _delta;

	private bool _mouseOver;

	private IntPtr _compositedWindow;

	private const uint RDW_ALLCHILDREN = 128u;

	private const uint RDW_UPDATENOW = 256u;

	[DllImport("user32.dll", EntryPoint = "GetWindowLong")]
	private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

	[DllImport("user32.dll", EntryPoint = "SetWindowLong")]
	private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

	[DllImport("user32.dll")]
	private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

	private void PaintNow()
	{
		RedrawWindow((_compositedWindow != IntPtr.Zero) ? _compositedWindow : base.Handle, IntPtr.Zero, IntPtr.Zero, 384u);
	}

	private void BeginCompositedDrag()
	{
		if (_compositedWindow != IntPtr.Zero)
		{
			return;
		}
		Form form = FindForm();
		if (form != null && form.IsHandleCreated)
		{
			int windowLong = GetWindowLong32(form.Handle, -20);
			if ((windowLong & 0x2000000) == 0)
			{
				SetWindowLong32(form.Handle, -20, windowLong | 0x2000000);
				_compositedWindow = form.Handle;
			}
		}
	}

	private void EndCompositedDrag()
	{
		if (!(_compositedWindow == IntPtr.Zero))
		{
			int windowLong = GetWindowLong32(_compositedWindow, -20);
			SetWindowLong32(_compositedWindow, -20, windowLong & -33554433);
			_compositedWindow = IntPtr.Zero;
		}
	}

	protected override void OnMouseCaptureChanged(EventArgs e)
	{
		base.OnMouseCaptureChanged(e);
		if (!base.Capture)
		{
			EndCompositedDrag();
		}
	}

	protected override void Dispose(bool disposing)
	{
		EndCompositedDrag();
		base.Dispose(disposing);
	}

	public SplitContainerAdv()
	{
		SetStyle(ControlStyles.ResizeRedraw, value: true);
		SetStyle(ControlStyles.AllPaintingInWmPaint, value: true);
		SetStyle(ControlStyles.UserPaint, value: true);
		SetStyle(ControlStyles.OptimizedDoubleBuffer, value: true);
		SetStyle(ControlStyles.ContainerControl, value: true);
		UpdateStyles();
	}

	protected override void OnPaint(PaintEventArgs e)
	{
		base.OnPaint(e);
		if (!Theme.Current.StylesControls)
		{
			e.Graphics.FillRectangle(SystemBrushes.Control, base.SplitterRectangle);
		}
		else
		{
			e.Graphics.FillRectangle(_mouseOver ? Theme.SelectedBackBrush : Theme.BackgroundBrush, base.SplitterRectangle);
		}
	}

	protected override void OnKeyDown(KeyEventArgs e)
	{
		if (!base.IsSplitterFixed)
		{
			switch (e.KeyData)
			{
			case Keys.Right:
			case Keys.Down:
				base.SplitterDistance += base.SplitterIncrement;
				break;
			case Keys.Left:
			case Keys.Up:
				base.SplitterDistance -= base.SplitterIncrement;
				break;
			}
			Invalidate();
		}
	}

	protected override void OnMouseDown(MouseEventArgs e)
	{
		if (base.Orientation == Orientation.Vertical)
		{
			_delta = base.SplitterDistance - e.X;
			Cursor.Current = Cursors.VSplit;
		}
		else
		{
			_delta = base.SplitterDistance - e.Y;
			Cursor.Current = Cursors.HSplit;
		}
		base.IsSplitterFixed = true;
		if (e.Button == MouseButtons.Left)
		{
			BeginCompositedDrag();
		}
	}

	protected override void OnMouseEnter(EventArgs e)
	{
		base.OnMouseEnter(e);
		_mouseOver = true;
		Invalidate();
	}

	protected override void OnMouseMove(MouseEventArgs e)
	{
		if (base.IsSplitterFixed)
		{
			if (e.Button == MouseButtons.Left)
			{
				int num = base.SplitterDistance;
				if (base.Orientation == Orientation.Vertical)
				{
					if (e.X > 0 && e.X < base.Width)
					{
						base.SplitterDistance = ((e.X + _delta >= 0) ? (e.X + _delta) : 0);
					}
				}
				else if (e.Y > 0 && e.Y < base.Height)
				{
					base.SplitterDistance = ((e.Y + _delta >= 0) ? (e.Y + _delta) : 0);
				}
				if (base.SplitterDistance != num)
				{
					Invalidate();
					PaintNow();
				}
			}
			else
			{
				base.IsSplitterFixed = false;
				Invalidate();
			}
		}
		else if (base.SplitterRectangle.Contains(e.Location))
		{
			Cursor = ((base.Orientation == Orientation.Vertical) ? Cursors.VSplit : Cursors.HSplit);
		}
	}

	protected override void OnMouseLeave(EventArgs e)
	{
		base.OnMouseLeave(e);
		Cursor = Cursors.Default;
		_mouseOver = false;
		Invalidate();
	}

	protected override void OnMouseUp(MouseEventArgs e)
	{
		_delta = 0;
		base.IsSplitterFixed = false;
		Cursor.Current = Cursors.Default;
		EndCompositedDrag();
	}
}
