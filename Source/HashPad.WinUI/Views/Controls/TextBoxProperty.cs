using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace HashPad.Views.Controls;

public class TextBoxProperty
{
	public static bool GetSelectAllOnFocus(DependencyObject obj)
	{
		return (bool)obj.GetValue(SelectAllOnFocusProperty);
	}
	public static void SetSelectAllOnFocus(DependencyObject obj, bool value)
	{
		obj.SetValue(SelectAllOnFocusProperty, value);
	}
	public static readonly DependencyProperty SelectAllOnFocusProperty =
		DependencyProperty.RegisterAttached(
			"SelectAllOnFocus",
			typeof(bool),
			typeof(TextBoxProperty),
			new PropertyMetadata(false, OnSelectAllOnFocusPropertyChanged));

	// Changed for migration.
	[WinRT.DynamicWindowsRuntimeCast(typeof(TextBox))]
	private static void OnSelectAllOnFocusPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not TextBox textBox)
			return;

		if ((bool)e.NewValue)
		{
			textBox.PointerPressed += OnPointerPressed;
			textBox.GotFocus += OnGotFocus;
		}
		else
		{
			textBox.PointerPressed -= OnPointerPressed;
			textBox.GotFocus -= OnGotFocus;
		}

		static void OnPointerPressed(object sender, PointerRoutedEventArgs e)
		{
			var textBox = (TextBox)sender;
			if (textBox.FocusState != FocusState.Unfocused)
				return;

			// Trigger GotFocus event.
			textBox.Focus(FocusState.Pointer);
			e.Handled = true;
		}

		static void OnGotFocus(object sender, RoutedEventArgs e)
		{
			var textBox = (TextBox)e.OriginalSource;
			textBox.SelectAll();
		}
	}
}