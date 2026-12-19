using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;

namespace HashPad.Views;

internal partial class WindowSizeToContentHandler : IDisposable
{
	#region Win32

	[LibraryImport("Dwmapi.dll")]
	private static partial int DwmGetWindowAttribute(
		nint hwnd,
		int attribute, // dwAttribute,
		out RECT rect, // pvAttribute,
		int size); // cbAttribute

	[LibraryImport("User32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool GetWindowRect(
		nint hWnd,
		out RECT rect); // lpRect

	[StructLayout(LayoutKind.Sequential)]
	private struct RECT
	{
		public int left;
		public int top;
		public int right;
		public int bottom;
	}

	private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
	private const int S_OK = 0;

	#endregion

	/// <summary>
	/// Attaches a WindowSizeToContent instance.
	/// </summary>
	/// <remarks>
	/// content is XamlRoot.Content's child and to be measured limitlessly
	/// (e.g. child of Grid column and row that are set to be "Auto").
	/// content must not be XamlRoot.Content itself because it is not measured limitlessly.
	/// </remarks>
	public static WindowSizeToContentHandler Attach(Window window, FrameworkElement content)
	{
		return new WindowSizeToContentHandler(window, content);
	}

	private readonly Window _window;
	private readonly FrameworkElement _content;
	private readonly DispatcherQueue _queue;

	[WinRT.DynamicWindowsRuntimeCast(typeof(OverlappedPresenter))]
	private WindowSizeToContentHandler(Window window, FrameworkElement content)
	{
		_window = window ?? throw new ArgumentNullException(nameof(window));
		_content = content ?? throw new ArgumentNullException(nameof(content));
		_queue = window.DispatcherQueue;

		if (window.AppWindow.Presenter is not OverlappedPresenter presenter)
			throw new InvalidOperationException("OverlappedPresenter is required.");

		presenter.IsResizable = false;
		presenter.IsMaximizable = false;

		content.Loaded += OnLoaded;
		content.LayoutUpdated += OnLayoutUpdated;

		if (content.IsLoaded)
			OnLoaded(content, null);
	}

	private XamlRoot _xamlRoot;

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if ((_xamlRoot is null) && (_content.XamlRoot is not null))
		{
			_xamlRoot = _content.XamlRoot;
			_xamlRoot.Changed += OnXamlRootChanged; // DPI change, etc.
		}
		Schedule();
	}

	private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => Schedule();
	private void OnLayoutUpdated(object sender, object e) => Schedule();

	#region IDisposable

	private bool _disposed;

	public void Dispose()
	{
		if (_disposed)
			return;

		_content.Loaded -= OnLoaded;
		_content.LayoutUpdated -= OnLayoutUpdated;

		if (_xamlRoot is not null)
			_xamlRoot.Changed -= OnXamlRootChanged;

		_disposed = true;
	}

	#endregion

	private bool _pending;

	private void Schedule()
	{
		if (_pending || _disposed)
			return;

		_pending = true;
		_queue.TryEnqueue(() =>
		{
			_pending = false;

			if (!_disposed)
				Apply();
		});
	}

	private double _lastScale;
	private SizeInt32 _lastClientSize;

	private void Apply()
	{
		var appWindow = _window.AppWindow;

		if (appWindow.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Restored })
			return; // Exit if the window is maximized or minimized, etc.

		if (_xamlRoot is null)
			return;

		// Get desired client size (in physical pixels).
		Size desiredContentSize = _content.DesiredSize; // DIP
		if (desiredContentSize.Width <= 0 || desiredContentSize.Height <= 0)
			return; // Exit if the window has not rendered yet.

		var scale = _xamlRoot.RasterizationScale;
		SizeInt32 desiredClientSize = new(
			(int)Math.Ceiling(desiredContentSize.Width * scale),
			(int)Math.Ceiling(desiredContentSize.Height * scale));

		// Check if DIP changed or expected client size changed.
		SizeInt32 actualClientSize = appWindow.ClientSize;

		if ((scale == _lastScale) &&
			((desiredClientSize == actualClientSize) ||
			 (desiredClientSize == _lastClientSize)))
			return;

		_lastScale = scale;
		_lastClientSize = desiredClientSize;

		// Compute expected window size (in physical pixels) including invisible margin.
		SizeInt32 expectedWindowSize = new(
			(desiredClientSize.Width + (appWindow.Size.Width - actualClientSize.Width)),
			(desiredClientSize.Height + (appWindow.Size.Height - actualClientSize.Height)));

		// Compute window rectangle taking into account working area and window invisible margin.
		PointInt32 windowPosition = appWindow.Position;
		ThicknessInt32 invisibleMargin = GetWindowInvisibleMargin(appWindow.Id);

		RectInt32 workArea = DisplayArea.GetFromWindowId(appWindow.Id, DisplayAreaFallback.Nearest).WorkArea;

		int visibleWindowW = Math.Min((expectedWindowSize.Width - invisibleMargin.Left - invisibleMargin.Right), workArea.Width);
		int visibleWindowH = Math.Min((expectedWindowSize.Height - invisibleMargin.Top - invisibleMargin.Bottom), workArea.Height);

		int visibleWindowX = Math.Max(workArea.X, Math.Min((windowPosition.X + invisibleMargin.Left), (workArea.X + workArea.Width - visibleWindowW)));
		int visibleWindowY = Math.Max(workArea.Y, Math.Min((windowPosition.Y + invisibleMargin.Top), (workArea.Y + workArea.Height - visibleWindowH)));

		RectInt32 computedWindowRect = new(
			(visibleWindowX - invisibleMargin.Left),
			(visibleWindowY - invisibleMargin.Top),
			(visibleWindowW + invisibleMargin.Left + invisibleMargin.Right),
			(visibleWindowH + invisibleMargin.Top + invisibleMargin.Bottom));

		// Apply computed window rectangle.
		appWindow.MoveAndResize(computedWindowRect);
	}

	private readonly record struct ThicknessInt32(int Left, int Top, int Right, int Bottom);

	private static ThicknessInt32 GetWindowInvisibleMargin(WindowId windowId)
	{
		nint windowHandle = Win32Interop.GetWindowFromWindowId(windowId);

		if (GetWindowRect(windowHandle, out RECT outer))
		{
			if (DwmGetWindowAttribute(
				windowHandle,
				DWMWA_EXTENDED_FRAME_BOUNDS,
				out RECT inner,
				Unsafe.SizeOf<RECT>()) == S_OK)
			{
				return new ThicknessInt32(
					inner.left - outer.left,
					inner.top - outer.top,
					outer.right - inner.right,
					outer.bottom - inner.bottom);
			}
		}
		return default;
	}
}