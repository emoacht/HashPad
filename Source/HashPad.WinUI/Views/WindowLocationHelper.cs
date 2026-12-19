using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

using HashPad.Models;

namespace HashPad.Views;

internal partial class WindowLocationHelper
{
	#region Win32

	[LibraryImport("User32.dll")]
	private static partial uint GetDpiForWindow(nint hwnd);

	private const double DefaultPixelsPerInch = 96D;

	[LibraryImport("User32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool GetWindowPlacement(
		nint hWnd,
		ref WINDOWPLACEMENT placement); // lpwndpl

	[StructLayout(LayoutKind.Sequential)]
	private struct WINDOWPLACEMENT
	{
		public uint length;
		public uint flags;
		public uint showCmd;
		public POINT ptMinPosition;
		public POINT ptMaxPosition;
		public RECT rcNormalPosition;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct POINT
	{
		public int x;
		public int y;

		public static implicit operator PointInt32(POINT point) => new PointInt32(point.x, point.y);
		public static implicit operator POINT(PointInt32 point) => new POINT { x = point.X, y = point.Y };
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct RECT
	{
		public int left;
		public int top;
		public int right;
		public int bottom;
	}

	#endregion

	public static double GetWindowDpiScale(Window window)
	{
		nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(window);
		return GetDpiForWindow(windowHandle) / DefaultPixelsPerInch;
	}

	public static void MoveAndResize(Window window, FrameworkElement content)
	{
		var appWindow = window.AppWindow;

		var scale = GetWindowDpiScale(window);
		var clientSize = new SizeInt32(
			(int)(double.MaxNumber(content.MinWidth, content.Width) * scale),
			(int)(double.MaxNumber(content.MinHeight, content.Height) * scale));

		if (PlatformInfo.IsPackaged && TryGet(out int x, out int y))
		{
			var displayAreas = DisplayArea.FindAll();
			for (int i = 0; i < displayAreas.Count; i++) // Casting for foreach throws InvalidCastException.
			{
				var workArea = displayAreas[i].WorkArea;
				if ((workArea.X <= x) && (x + clientSize.Width <= workArea.X + workArea.Width) &&
					(workArea.Y <= y) && (y + clientSize.Height <= workArea.Y + workArea.Height))
				{
					appWindow.Move(new PointInt32(x, y));
					break;
				}
			}
		}

		appWindow.ResizeClient(clientSize);
	}

	[WinRT.DynamicWindowsRuntimeCast(typeof(OverlappedPresenter))]
	public static void Save(Window window)
	{
		if (!PlatformInfo.IsPackaged)
			return;

		var appWindow = window.AppWindow;

		if ((appWindow.Presenter is OverlappedPresenter presenter) &&
			(presenter.State is OverlappedPresenterState.Restored))
		{
			Save(appWindow.Position);
		}
		else
		{
			nint windowHandle = Win32Interop.GetWindowFromWindowId(appWindow.Id);
			var placement = new WINDOWPLACEMENT { length = (uint)Unsafe.SizeOf<WINDOWPLACEMENT>() };
			if (GetWindowPlacement(windowHandle, ref placement))
			{
				Save(placement.rcNormalPosition.left, placement.rcNormalPosition.top);
			}
		}
	}

	#region Accessor

	private const string WindowLocationX = "WindowLocationX";
	private const string WindowLocationY = "WindowLocationY";

	private static bool TryGet(out int x, out int y)
	{
		if (SettingsAccessor.TryGetValue(out int xx, WindowLocationX) &&
			SettingsAccessor.TryGetValue(out int yy, WindowLocationY))
		{
			x = xx;
			y = yy;
			return true;
		}
		x = 0;
		y = 0;
		return false;
	}

	private static void Save(PointInt32 point) => Save(point.X, point.Y);

	private static void Save(int x, int y)
	{
		SettingsAccessor.SetValue(x, WindowLocationX);
		SettingsAccessor.SetValue(y, WindowLocationY);
	}

	#endregion
}