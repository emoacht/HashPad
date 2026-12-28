using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;

using HashPad.Models;

namespace HashPad.ViewModels;

public partial class HashViewModel : ObservableObject
{
	#region Property

	public HashType HashType { get; }
	public string HashName => HashType.ToNameString();
	public string HashFunction => HashType.ToFunctionString();

	public string HashValue
	{
		get => MainWindowViewModel.IsExpectedValueLower ? _hashValue?.ToLower() : _hashValue;
		set => SetProperty(ref _hashValue, value);
	}
	private string _hashValue;

	// Changed for migration.
	public bool IsTarget
	{
		get => _isTarget;
		set
		{
			if (SetProperty(ref _isTarget, value) && value)
				IsVisible = true;
		}
	}
	private bool _isTarget;

	// Changed for migration.
	[ObservableProperty]
	public partial bool IsReading { get; private set; }

	// Changed for migration.
	[ObservableProperty]
	public partial double ProgressRate { get; private set; }

	internal bool HasRead => !string.IsNullOrEmpty(HashValue);

	// Changed for migration.
	[ObservableProperty]
	public partial bool HasMatch { get; set; }

	// Added for migration.
	public bool IsVisible
	{
		get => _isVisible;
		set
		{
			if (SetProperty(ref _isVisible, value) && !value)
				IsTarget = false;
		}
	}
	private bool _isVisible;

	[ObservableProperty]
	public partial bool IsLast { get; set; }

	#endregion

	// Added for migration.
	private readonly DispatcherQueue _queue;

	// Changed for migration.
	public HashViewModel(DispatcherQueue queue, HashType hashType)
	{
		this._queue = queue ?? throw new ArgumentNullException(nameof(queue));
		this.HashType = hashType;
	}

	internal async Task ComputeAsync(Stream stream, CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(stream);

		if (!IsTarget)
			return;

		HashValue = string.Empty;
		HasMatch = false;
		ProgressRate = 0;

		try
		{
			IsReading = true;

			var progress = new Progress<StreamProgress>(x => ProgressRate = x.Rate);
			HashValue = await HashChecker.ComputeHashAsync(stream, HashType, progress, cancellationToken);
		}
		finally
		{
			IsReading = false;
		}
	}

	// Changed for migration.
	internal void Compare(string expectedValue)
	{
		var hasMatch = !string.IsNullOrEmpty(HashValue) && HashValue.Equals(expectedValue, StringComparison.OrdinalIgnoreCase);
		if (_queue.HasThreadAccess)
		{
			HasMatch = hasMatch;
		}
		else
		{
			_queue.TryEnqueue(() => HasMatch = hasMatch);
		}
	}

	internal void Update()
	{
		OnPropertyChanged(nameof(HashValue));
	}

	internal void Clear()
	{
		HashValue = string.Empty;
		HasMatch = false;
	}
}

// Added for migration.
[WinRT.GeneratedBindableCustomProperty]
public partial class HashViewModelGroup : ObservableObject
{
	public string Name { get; }
	public ObservableCollection<HashViewModel> Items { get; }

	[ObservableProperty]
	public partial bool IsExpanded { get; set; }

	public HashViewModelGroup(string name, IEnumerable<HashViewModel> items)
	{
		Name = name;
		Items = new ObservableCollection<HashViewModel>(items);
		IsExpanded = Items.Any(x => x.IsVisible);
	}

	partial void OnIsExpandedChanged(bool value)
	{
		foreach (var item in Items)
			item.IsVisible = value;
	}
}