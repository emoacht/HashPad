using System;
using System.IO;

using HashPad.Models.Shell;

namespace HashPad.Models;

internal static class ShortcutHelper
{
	public static (string name, string executablePath, string aliasPath) GetNamePaths()
	{
		string aliasPath = null;
		if (PlatformInfo.IsPackaged)
		{
			// Get path to app execution alias.
			var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
				@"Microsoft\WindowsApps",
				Path.GetFileName(ProductInfo.Location));
			if (File.Exists(path))
				aliasPath = path;
		}

		return ((ProductInfo.Title ?? ProductInfo.Product), ProductInfo.Location, aliasPath);
	}

	private static string GetShortcutPath(string name) =>
		Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SendTo), $"{name}.lnk");

	// Changed for migration.
	public static bool Exists()
	{
		var (name, executablePath, aliasPath) = GetNamePaths();

		var shortcutPath = GetShortcutPath(name);
		if (!File.Exists(shortcutPath))
			return false;

		var shortcut = new ShellShortcut();
		shortcut.Load(shortcutPath);
		return string.Equals(shortcut.TargetPath, (aliasPath ?? executablePath), StringComparison.OrdinalIgnoreCase);
	}

	// Changed for migration.
	public static void Create()
	{
		var (name, executablePath, aliasPath) = GetNamePaths();
		var shortcutPath = GetShortcutPath(name);

		var shortcut = new ShellShortcut
		{
			Description = name,
			TargetPath = (aliasPath ?? executablePath),
			IconLocation = (executablePath, 0)
		};
		shortcut.Save(shortcutPath);
	}

	// Changed for migration.
	public static void Remove()
	{
		var (name, _, _) = GetNamePaths();
		var shortcutPath = GetShortcutPath(name);

		File.Delete(shortcutPath);
	}
}