using System.Collections.Generic;

namespace HashPad.Models.Shell;

internal class ShellJumpList
{
	private readonly List<ShellHelper.IShellLink> _links = [];

	public void AddTask(ShellJumpTask task)
	{
		var link = ShellHelper.CreateShellLink();
		ShellHelper.SetTitle(link, task.Title);
		link.SetDescription(task.Description);
		link.SetPath(task.TargetPath);
		link.SetArguments(task.Arguments);		
		link.SetIconLocation(task.IconLocation.path, task.IconLocation.index);
		_links.Add(link);
	}

	/// <summary>
	/// Applies jump tasks of jump list.
	/// </summary>
	public void Apply() => ShellHelper.Apply(_links);
}

internal class ShellJumpTask
{
	public string Title { get; set; }
	public string Description { get; set; }
	public string TargetPath { get; set; }
	public string Arguments { get; set; }	
	public (string path, int index) IconLocation { get; set; }
}