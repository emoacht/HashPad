
namespace HashPad.Models.Shell;

internal class ShellShortcut
{
	private readonly ShellHelper.IShellLink _link;

	public ShellShortcut()
	{
		this._link = ShellHelper.CreateShellLink();
	}

	public string TargetPath
	{
		get => ShellHelper.GetTargetPath(_link);
		set => _link.SetPath(value);
	}

	public string Description
	{
		get => ShellHelper.GetDescription(_link);
		set => _link.SetDescription(value);
	}

	public string Arguments
	{
		get => ShellHelper.GetArguments(_link);
		set => _link.SetArguments(value);
	}

	/// <summary>
	/// Icon location (icon file path and index in the file)
	/// </summary>
	/// <remarks>The first index is 0.</remarks>
	public (string path, int index) IconLocation
	{
		get => ShellHelper.GetIconLocation(_link);
		set => _link.SetIconLocation(value.path, value.index);
	}

	public string Title
	{
		get => ShellHelper.GetTitle(_link);
		set => ShellHelper.SetTitle(_link, value);
	}

	/// <summary>
	/// Loads a shortcut file.
	/// </summary>
	public void Load(string shortcutPath) => ShellHelper.Load(_link, shortcutPath);

	/// <summary>
	/// Saves a shortcut file.
	/// </summary>
	public void Save(string shortcutPath) => ShellHelper.Save(_link, shortcutPath);
}