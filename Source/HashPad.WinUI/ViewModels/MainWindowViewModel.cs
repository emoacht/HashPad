using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.Windows.Storage.Pickers;

using HashPad.Models;

namespace HashPad.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
	#region Property

	public string SourceFilePath
	{
		get => _sourceFilePath;
		set
		{
			if (SetProperty(ref _sourceFilePath, value))
			{
				OnCanComputeChanged();
			}
		}
	}
	private string _sourceFilePath;

	// Changed for migration.
	public string ExpectedValue
	{
		get => _expectedValue;
		set
		{
			if (SetProperty(ref _expectedValue, value.Trim()))
			{
				IsExpectedValueLower = StringHelper.IsOverHalfLower(_expectedValue);
				_ = ThrottleExpectedValueAsync(value);
			}
		}
	}
	private string _expectedValue = null;

	public static bool IsExpectedValueLower { get; private set; }

	// Added for migration.
	private CancellationTokenSource _cts;

	// Added for migration.
	private async Task ThrottleExpectedValueAsync(string value)
	{
		_cts?.Cancel();
		_cts = new CancellationTokenSource();
		try
		{
			await Task.Delay(TimeSpan.FromMilliseconds(200), _cts.Token);

			SetEnabled(value);
			UpdateHashValues();
			CompareHashValues(value);
		}
		catch (TaskCanceledException)
		{
		}
	}

	public bool IsReading
	{
		get => _isReading;
		set
		{
			if (SetProperty(ref _isReading, value))
			{
				OnCanComputeChanged();
			}
		}
	}
	private bool _isReading;

	// Changed for migration.
	[ObservableProperty]
	public partial double ProgressRate { get; set; } = 0D;

	public bool IsSendToAdded
	{
		get => _isSendToAdded;
		set
		{
			if (SetProperty(ref _isSendToAdded, value))
			{
				if (_isSendToAdded)
					ShortcutManager.Add();
				else
					ShortcutManager.Remove();
			}
		}
	}
	private bool _isSendToAdded = ShortcutHelper.Exists();

	internal void Update()
	{
		IsSendToAdded = ShortcutHelper.Exists();
	}

	// Changed for migration.
	[ObservableProperty]
	public partial bool IsUpdateAppAvailable { get; private set; }

	public bool CanUpdateApp
	{
		get => _canUpdateApp;
		private set
		{
			if (SetProperty(ref _canUpdateApp, value))
				UpdateAppCommand.NotifyCanExecuteChanged();
		}
	}
	private bool _canUpdateApp = true;

	// Changed for migration.
	[ObservableProperty]
	public partial string UpdateAppMessage { get; private set; }

	#endregion

	public IReadOnlyCollection<HashViewModel> Hashes { get; }

	// Added for migration.
	public CollectionViewSource HashGroupsSource { get; }

	public Settings Settings { get; } = new();

	public MainWindowViewModel() : this(GetHashTypes())
	{ }

	private static IReadOnlyList<HashType> GetHashTypes()
	{
		var types = new List<HashType>(9);
		void Add(HashType type) => types.Add(type);
		void CheckThenAdd(HashType type)
		{
			try
			{
				using var algorithm = type.GetAlgorithm();
				Add(type);
			}
			catch (Exception)
			{
				// TargetInvocationException will be thrown if the algorithm was used with FIPS mode enabled,
				// but is not FIPS compatible.
				// https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.md5.create 
				Trace.WriteLine($"{type.ToNameString()} is not allowed.");
			}
		}

		CheckThenAdd(HashType.Sha1); // 1
		Add(HashType.Sha2_256); // 2
		Add(HashType.Sha2_384); // 3
		Add(HashType.Sha2_512); // 4

		// SHA-3 algorithms are supported by the OS on Windows 11 24H2 or greater.
		// https://learn.microsoft.com/en-us/windows/whats-new/whats-new-windows-11-version-24h2#sha-3-support
		if (OsVersion.Is11Build26100OrGreater)
		{
			Add(HashType.Sha3_256); // 5
			Add(HashType.Sha3_384); // 6
			Add(HashType.Sha3_512); // 7
		}

		CheckThenAdd(HashType.Md5); // 8
		Add(HashType.Crc_32); // 9

		return types;
	}

	// Added for migration.
	private readonly DispatcherQueue _queue;

	// Changed for migration.
	public MainWindowViewModel(IReadOnlyCollection<HashType> types)
	{
		if (types is not { Count: > 0 })
			throw new ArgumentNullException(nameof(types));

		// In WinUI 3, PropertyChanged for properties bound to view must be raised on UI thread.
		_queue = DispatcherQueue.GetForCurrentThread();

		Hashes = types.Select(x => new HashViewModel(_queue, x)).ToArray();
		Hashes.Last().IsLast = true;

		foreach (var h in Hashes)
			h.PropertyChanged += OnHashPropertyChanged;

		SetEnabled();

		var groups = Hashes
			.GroupBy(x => x.HashFunction)
			.Select(y => new HashViewModelGroup(y.Key, y))
			.ToList();

		HashGroupsSource = new CollectionViewSource
		{
			IsSourceGrouped = true,
			ItemsPath = new PropertyPath(nameof(HashViewModelGroup.Items)),
			Source = groups
		};

		CheckUpdateAppAvailableAsync().ContinueWith(x =>
		{
			if (x.Result)
				IsUpdateAppAvailable = true;
		});
	}

	private void OnHashPropertyChanged(object sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(HashViewModel.IsTarget):
				var h = (HashViewModel)sender;
				if (h.IsTarget)
					Settings.LastTargetHashType = h.HashType;

				break;

			case nameof(HashViewModel.IsReading):
				IsReading = Hashes.Any(x => x.IsReading);
				break;

			case nameof(HashViewModel.ProgressRate):
				ProgressRate = Hashes.FirstOrDefault(x => x.IsReading)?.ProgressRate ?? 0D;
				break;
		}
	}

	private void SetEnabled(in string expectedValue = null)
	{
		if (expectedValue is null)
		{
			if (Hashes.All(x => !x.IsTarget))
			{
				if (Settings.LastTargetHashType != default)
					Hashes.First(x => x.HashType == Settings.LastTargetHashType).IsTarget = true;
				else
					Hashes.First().IsTarget = true;
			}
		}
		else if (HashTypeHelper.TryGetHashType(expectedValue.Length, (OsVersion.Is11Build26100OrGreater && Settings.PrefersSha3), out HashType type))
		{
			foreach (var h in Hashes.Where(x => !(x.IsTarget && (x.IsReading || x.HasRead))))
				h.IsTarget = (h.HashType == type);
		}
	}

	public void Close()
	{
		if (!string.IsNullOrWhiteSpace(SourceFilePath))
			Settings.LastSourceFolderPath = Path.GetDirectoryName(SourceFilePath);

		Stop();
	}

	#region Operation Command

	public IAsyncRelayCommand<IEnumerable<string>> CheckCommand => _checkCommand ??= new(paths => CheckFileAsync(paths));
	private AsyncRelayCommand<IEnumerable<string>> _checkCommand;

	public IAsyncRelayCommand BrowseCommand => _browseCommand ??= new(() => SelectFileAsync());
	private AsyncRelayCommand _browseCommand;

	// Changed for migration.
	public IAsyncRelayCommand ReadCommand => _readCommand ??= new(() => ReadClipboardAsync());
	private AsyncRelayCommand _readCommand;

	public IAsyncRelayCommand ComputeCommand => _computeCommand ??= new(() => ComputeHashValuesAsync(), () => CanCompute);
	private AsyncRelayCommand _computeCommand;

	public IRelayCommand StopCommand => _stopCommand ??= new(() => Stop(), () => CanStop);
	private RelayCommand _stopCommand;

	#endregion

	// Changed for migration.
	private async Task CheckFileAsync(IEnumerable<string> paths)
	{
		var filePath = paths?.FirstOrDefault(x => File.Exists(x));
		if (filePath is null)
		{
			var filePaths = PathHelper.Restore(paths?.ToArray());
			if (filePaths is { Length: 1 })
			{
				filePath = filePaths.Single();
			}
			return;
		}

		SourceFilePath = Path.GetFullPath(filePath);

		if (Settings.ComputesAutomatically)
			await ComputeHashValuesAsync();
	}

	// Changed for migration.
	private async Task SelectFileAsync()
	{
		var initialFolder = !string.IsNullOrWhiteSpace(SourceFilePath)
			? Path.GetDirectoryName(SourceFilePath)
			: Settings.LastSourceFolderPath;

		var windowId = ((App)App.Current).MainWindow.AppWindow.Id;
		var picker = new FileOpenPicker(windowId)
		{
			SuggestedStartFolder = initialFolder,
			SuggestedStartLocation = PickerLocationId.Desktop,
			FileTypeFilter = { "*" },
		};

		var result = await picker.PickSingleFileAsync();
		if (result is null)
			return;

		SourceFilePath = result.Path;

		if (Settings.ComputesAutomatically)
			await ComputeHashValuesAsync();
	}

	// Changed for migration.
	private async Task ReadClipboardAsync()
	{
		var (success, value) = await ClipboardHelper.ReadHexTextAsync();
		if (success &&
			HashTypeHelper.TryGetHashType(value.Trim().Length, (OsVersion.Is11Build26100OrGreater && Settings.PrefersSha3), out _))
		{
			ExpectedValue = value;
		}
	}

	private bool CanCompute => !string.IsNullOrEmpty(SourceFilePath) && !IsReading;

	private void OnCanComputeChanged() => ComputeCommand.NotifyCanExecuteChanged();

	private bool CanStop { get; set; }

	private void OnCanStopChanged() => StopCommand.NotifyCanExecuteChanged();

	private CancellationTokenSource _computeTokenSource;

	private void Stop()
	{
		if (CanStop && _computeTokenSource is { IsCancellationRequested: false })
			_computeTokenSource.Cancel();
	}

	// Changed for migration.
	private async Task ComputeHashValuesAsync()
	{
		if (!File.Exists(SourceFilePath))
			return;

		if (string.IsNullOrWhiteSpace(ExpectedValue) && Settings.ReadsAutomatically)
			await ReadClipboardAsync();

		ClearHashValues();

		try
		{
			_computeTokenSource = new CancellationTokenSource();
			CanStop = true;
			OnCanStopChanged();

			using (var fs = new FileStream(SourceFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
			{
				while (true)
				{
					var h = Hashes.FirstOrDefault(x => x.IsTarget && !x.HasRead);
					if (h is null)
						break;

					await h.ComputeAsync(fs, _computeTokenSource.Token);
					h.Compare(ExpectedValue);
				}
			}

			MessageSound.Asterisk.Play();
		}
		catch (Exception ex)
		{
			Debug.WriteLine($"Failed to compute hash values.\r\n{ex}");
		}
		finally
		{
			CanStop = false;
			OnCanStopChanged();
			_computeTokenSource.Dispose();
			_computeTokenSource = null;
		}
	}

	private void UpdateHashValues()
	{
		foreach (var h in Hashes)
			h.Update();
	}

	private void ClearHashValues()
	{
		foreach (var h in Hashes)
			h.Clear();
	}

	private void CompareHashValues(string expectedValue)
	{
		Parallel.ForEach(Hashes, h => h.Compare(expectedValue));
	}

	// Changed for migration.
	public void OpenSite() => _ = OpenUrlAsync(Properties.Resources.SiteUrl);
	public void OpenLicense() => _ = OpenUrlAsync(Properties.Resources.LicenseUrl);

	private static Task OpenUrlAsync(string url) => Windows.System.Launcher.LaunchUriAsync(new Uri(url)).AsTask();

	public IAsyncRelayCommand UpdateAppCommand => _updateAppCommand ??= new(() => UpdateAppAsync(), () => CanUpdateApp);
	private AsyncRelayCommand _updateAppCommand;

	private Task<bool> CheckUpdateAppAvailableAsync() => StoreHelper.CheckUpdateAsync();

	// Changed for migration.
	private async Task UpdateAppAsync()
	{
		try
		{
			CanUpdateApp = false;

			var windowId = ((App)App.Current).MainWindow.AppWindow.Id;
			var updateTask = StoreHelper.ProceedUpdateAsync(windowId);
			await Task.WhenAll(Task.Delay(TimeSpan.FromSeconds(2)), updateTask);

			var (_, message) = await updateTask;
			UpdateAppMessage = message;
		}
		finally
		{
			CanUpdateApp = true;
		}
	}

	// Added for migration.
	public string Configuration
	{
		get
		{
#if PACKAGED_DEBUG // Packaged-Debug is set to match DEBUG as well.
			return "Packaged-Debug";
#elif DEBUG
			return "Debug";
#elif PACKAGED_RELEASE
			return $"Packaged-Release{(System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported ? "" : " AOT")}";
#else
			return "Release";
#endif
		}
	}
}