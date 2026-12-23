using System.Linq;
using System.Windows;

namespace HashPad.Models;

internal static class ClipboardHelper
{
	public static bool TryReadHexText(out string text)
	{
		text = null;

		if (!Clipboard.ContainsText(TextDataFormat.Text))
			return false;

		var buffer = Clipboard.GetText()?.Replace("-", string.Empty).Trim();
		if (string.IsNullOrEmpty(buffer))
			return false;

		if (!buffer.All(x => char.IsAsciiHexDigit(x)))
			return false;

		text = buffer;
		return true;
	}
}