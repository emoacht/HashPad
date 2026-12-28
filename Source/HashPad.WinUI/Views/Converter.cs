using System.Globalization;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Windows.UI.Text;

namespace HashPad.Views;

public static class Converter
{
	public static bool Inverted(bool value) => !value;

	public static Visibility ToVisibility(bool value) => value ? Visibility.Visible : Visibility.Collapsed;
	public static Visibility FalseToVisibility(bool value) => ToVisibility(!value);

	public static bool EmptyToBoolean(string s) => string.IsNullOrEmpty(s);
	public static bool NotEmptyToBoolean(string s) => !string.IsNullOrEmpty(s);

	public static Visibility EmptyToVisibility(string s) => ToVisibility(string.IsNullOrEmpty(s));
	public static Visibility NotEmptyToVisibility(string s) => ToVisibility(!string.IsNullOrEmpty(s));

	public static Visibility TrueAllToVisibility(bool value1, bool value2) => ToVisibility(value1 && value2);

	public static FontWeight ToFontWeight(bool value) => value ? FontWeights.Bold : FontWeights.Normal;

	public static Thickness ToThickness(bool value,
		double left1, double top1, double right1, double bottom1,
		double left2, double top2, double right2, double bottom2)
	{
		return value
			? new Thickness(left1, top1, right1, bottom1)
			: new Thickness(left2, top2, right2, bottom2);
	}

	public static Thickness TrueAndFalseToThickness(bool value1, bool value2,
		double left1, double top1, double right1, double bottom1,
		double left2, double top2, double right2, double bottom2)
	{
		return ToThickness((value1 && !value2),
			left1, top1, right1, bottom1,
			left2, top2, right2, bottom2);
	}

	public static string Format(string format, object arg0) => string.Format(CultureInfo.InvariantCulture, format, arg0);
	public static string Format(string format, object arg0, object arg1) => string.Format(CultureInfo.InvariantCulture, format, arg0, arg1);
}