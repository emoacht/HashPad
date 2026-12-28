using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;

namespace HashPad.Models;

public partial class Settings : ObservableObject
{
	public bool ComputesAutomatically
	{
		get => GetValue(ref _computesAutomatically);
		set => SetValue(ref _computesAutomatically, value);
	}
	private bool _computesAutomatically = true;

	public bool ReadsAutomatically
	{
		get => GetValue(ref _readsAutomatically);
		set => SetValue(ref _readsAutomatically, value);
	}
	private bool _readsAutomatically = true;

	public bool PrefersSha3
	{
		get => GetValue(ref _prefersSha3);
		set => SetValue(ref _prefersSha3, value);
	}
	private bool _prefersSha3;

	// Added for migration.
	public bool UsesAcrylic
	{
		get => GetValue(ref _usesAcrylic);
		set => SetValue(ref _usesAcrylic, value);
	}
	private bool _usesAcrylic;

	// Added for migration.
	public string LanguagePreference
	{
		get => GetValue(ref _languagePreference);
		set => SetValue(ref _languagePreference, value);
	}
	private string _languagePreference;

	internal string LastSourceFolderPath
	{
		get => GetValue(ref _lastSourceFolderPath);
		set => SetValue(ref _lastSourceFolderPath, value);
	}
	private string _lastSourceFolderPath;

	internal HashType LastTargetHashType
	{
		get => GetValue(ref _lastTargetHashType);
		set => SetValue(ref _lastTargetHashType, value);
	}
	private HashType _lastTargetHashType;

	#region Get/Set

	public static bool IsPersistent => PlatformInfo.IsPackaged;

	private T GetValue<T>(ref T storage, [CallerMemberName] string propertyName = null)
	{
		if (IsPersistent && SettingsAccessor.TryGetValue(out T value, propertyName))
			storage = value;

		return storage;
	}

	// Changed for migration.
	private void SetValue<T>(ref T storage, T value, [CallerMemberName] string propertyName = null)
	{
		if (IsPersistent)
		{
			SettingsAccessor.SetValue(value, propertyName);
			SetProperty(ref storage, value, propertyName);
		}
	}

	#endregion
}