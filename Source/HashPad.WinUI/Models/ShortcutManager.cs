using System;
using System.Linq;

using HashPad.Models.Shell;
using HashPad.Properties;

namespace HashPad.Models;

internal class ShortcutManager
{
	public const string AddOption = "/add";
	public const string RemoveOption = "/remove";

	public static bool Check(string[] args)
	{
		if (args is { Length: > 0 })
		{
			if (args.Contains(AddOption))
			{
				Add();
				return true;
			}
			if (args.Contains(RemoveOption))
			{
				Remove();
				return true;
			}
		}

		if (ShortcutHelper.Exists())
			SetRemoveJumpList();
		else
			SetAddJumpList();

		return false;
	}

	public static void Add()
	{
		ShortcutHelper.Create();
		SetRemoveJumpList();
	}

	public static void Remove()
	{
		ShortcutHelper.Remove();
		SetAddJumpList();
	}

	private static void SetAddJumpList() => SetJumpList(Resources.JumpAdd, Resources.JumpAddDescription, AddOption);
	private static void SetRemoveJumpList() => SetJumpList(Resources.JumpRemove, Resources.JumpRemoveDescription, RemoveOption);

	// Changed for migration.
	private static void SetJumpList(string title, string description, string arguments)
	{
		if (string.IsNullOrWhiteSpace(title))
			throw new ArgumentNullException(nameof(title), "Title cannot be null or whitespace.");

		var (_, executablePath, aliasPath) = ShortcutHelper.GetNamePaths();

		var jumpList = new ShellJumpList();
		jumpList.AddTask(new ShellJumpTask
		{
			Title = title,
			Description = description,
			TargetPath = (aliasPath ?? executablePath),
			Arguments = arguments,
			IconLocation = (executablePath, 0),
		});
		jumpList.Apply();
	}
}