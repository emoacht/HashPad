using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;

namespace HashPad.Models;

internal static class ClipboardHelper
{
	// Changed for migration.
	public static async Task<(bool success, string value)> ReadHexTextAsync()
	{
		try
		{
			var content = Clipboard.GetContent();
			if (content.Contains(StandardDataFormats.Text))
			{
				var buffer = await content.GetTextAsync();
				buffer = buffer?.Replace("-", string.Empty).Trim();
				if (!string.IsNullOrEmpty(buffer)
					&& buffer.All(x => IsHex(x)))
				{
					return (true, buffer);
				}
			}
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Failed to read hexadecimal text from clipboard.\r\n{ex}");
		}
		return (false, null);

		static bool IsHex(char c) => c is (>= '0' and <= '9') or (>= 'A' and <= 'F') or (>= 'a' and <= 'f');
	}
}