using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace HashPad.Views.Controls;

public partial class CursorButton : Button
{
	public InputSystemCursorShape CursorShape
	{
		[WinRT.DynamicWindowsRuntimeCast(typeof(InputSystemCursorShape))]
		get => (InputSystemCursorShape)GetValue(CursorShapeProperty);
		set => SetValue(CursorShapeProperty, value);
	}
	public static readonly DependencyProperty CursorShapeProperty =
		DependencyProperty.Register(
			"CursorShape",
			typeof(InputSystemCursorShape),
			typeof(CursorButton),
			new PropertyMetadata(InputSystemCursorShape.Arrow, OnCursorShapeChanged));

	[WinRT.DynamicWindowsRuntimeCast(typeof(InputSystemCursorShape))]
	private static void OnCursorShapeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		((CursorButton)d).ProtectedCursor = InputSystemCursor.Create((InputSystemCursorShape)e.NewValue);
	}
}