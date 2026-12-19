using System;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;

namespace HashPad.Views;

internal partial class WindowTitleBarHandler : IDisposable
{
	public static WindowTitleBarHandler Attach(Window window, FrameworkElement dragArea, FrameworkElement captionButtonsArea)
	{
		return new WindowTitleBarHandler(window, dragArea, captionButtonsArea);
	}

	private readonly Window _window;
	private readonly FrameworkElement _dragArea;
	private readonly FrameworkElement _captionButtonsArea;
	private readonly DispatcherQueue _queue;

	[WinRT.DynamicWindowsRuntimeCast(typeof(OverlappedPresenter))]
	private WindowTitleBarHandler(Window window, FrameworkElement dragArea, FrameworkElement captionButtonsArea)
	{
		_window = window ?? throw new ArgumentNullException(nameof(window));
		_dragArea = dragArea ?? throw new ArgumentNullException(nameof(dragArea));
		_captionButtonsArea = captionButtonsArea ?? throw new ArgumentNullException(nameof(captionButtonsArea));
		_queue = window.DispatcherQueue;

		if (window.AppWindow.Presenter is not OverlappedPresenter presenter)
			throw new InvalidOperationException("OverlappedPresenter is required.");

		presenter.SetBorderAndTitleBar(hasBorder: true, hasTitleBar: false);
		presenter.IsMaximizable = false;

		_dragArea.Loaded += OnLoaded;
		_dragArea.SizeChanged += OnLayoutChanged;
		_captionButtonsArea.SizeChanged += OnLayoutChanged;

		if (_dragArea.IsLoaded)
			OnLoaded(_dragArea, null);
	}

	private XamlRoot _xamlRoot;

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if ((_xamlRoot is null) && (_dragArea.XamlRoot is not null))
		{
			_xamlRoot = _dragArea.XamlRoot;
			_xamlRoot.Changed += OnXamlRootChanged; // DPI change, etc.
		}
		Schedule();
	}

	private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => Schedule();
	private void OnLayoutChanged(object sender, SizeChangedEventArgs e) => Schedule();

	#region IDisposable

	private bool _disposed;

	public void Dispose()
	{
		if (_disposed)
			return;

		_dragArea.Loaded -= OnLoaded;
		_dragArea.SizeChanged -= OnLayoutChanged;
		_captionButtonsArea.SizeChanged -= OnLayoutChanged;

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
		_queue.TryEnqueue(DispatcherQueuePriority.Low, () =>
		{
			_pending = false;

			if (!_disposed)
				Apply();
		});
	}

	private void Apply()
	{
		if (_xamlRoot is null)
			return;

		var scale = _xamlRoot.RasterizationScale;
		RectInt32 dragAreaRect = GetElementRect(_dragArea, scale);
		RectInt32 captionButtonsAreaRect = GetElementRect(_captionButtonsArea, scale);

		var source = InputNonClientPointerSource.GetForWindowId(_window.AppWindow.Id);
		source.SetRegionRects(NonClientRegionKind.Caption, [dragAreaRect]);
		source.SetRegionRects(NonClientRegionKind.Passthrough, [captionButtonsAreaRect]);
	}

	private static RectInt32 GetElementRect(FrameworkElement element, double scale)
	{
		var rect = element.TransformToVisual(null)
			.TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

		return new RectInt32(
			(int)Math.Round(rect.X * scale),
			(int)Math.Round(rect.Y * scale),
			(int)Math.Round(rect.Width * scale),
			(int)Math.Round(rect.Height * scale));
	}
}