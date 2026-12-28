using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;

using HashPad.Models;
using HashPad.ViewModels;

namespace HashPad.Views;

public partial class MainWindow : Window
{
	public MainWindowViewModel VM { get; } = new MainWindowViewModel();

	private readonly WindowSizeToContentHandler _sizeToContentHandler;
	private readonly WindowTitleBarHandler _titleBarHandler;

	public MainWindow()
	{
		SetCulture(VM.Settings.LanguagePreference);

		InitializeComponent();

		AppWindow.SetIcon("Assets/Hash.ico");

		SetSystemBackdrop();

		VM.Settings.PropertyChanged += OnSettingsPropertyChanged;

		// Do initial resize.
		WindowLocationHelper.MoveAndResize(this, RootGrid);

		// Subsequent resizes are managed by handlers.
		_sizeToContentHandler = WindowSizeToContentHandler.Attach(this, RootGrid);
		_titleBarHandler = WindowTitleBarHandler.Attach(this, DragArea, CaptionButtonsArea);

		RootGrid.Loaded += OnRootGridLoaded;
		RootGrid.DragOver += OnRootGridDragOver;
		RootGrid.Drop += OnRootGridDrop;

		DragArea.PointerPressed += OnNonMenuPainPointerPressed;
		MainPain.PointerPressed += OnNonMenuPainPointerPressed;

		// AppWindow.Closing may not fire.
		this.Closed += OnClosed;

		PrepareMenuAppTitle();
	}

	private void SetSystemBackdrop()
	{
		SystemBackdrop = (!MicaController.IsSupported() || VM.Settings.UsesAcrylic)
			? new DesktopAcrylicBackdrop()
			: new MicaBackdrop();
	}

	private void OnSettingsPropertyChanged(object sender, PropertyChangedEventArgs e)
	{
		switch (e.PropertyName)
		{
			case nameof(Settings.UsesAcrylic):
				SetSystemBackdrop();
				break;
		}
	}

	private async void OnRootGridLoaded(object sender, RoutedEventArgs e)
	{
		var args = Environment.GetCommandLineArgs().Skip(1); // The first element is this executable file path.
		await VM.CheckCommand.ExecuteAsync(args);
	}

	#region Drag & drop event handlers

	private void OnRootGridDragOver(object sender, DragEventArgs e)
	{
		e.AcceptedOperation = DataPackageOperation.Copy;
		e.DragUIOverride.Caption = Properties.Resources.DropFile;
	}

	private async void OnRootGridDrop(object sender, DragEventArgs e)
	{
		if (e.DataView.Contains(StandardDataFormats.StorageItems))
		{
			var items = await e.DataView.GetStorageItemsAsync();
			await VM.CheckCommand.ExecuteAsync(items?.Select(x => x.Path));
		}
	}

	#endregion

	#region Caption buttons click event handlers

	private void OnNonMenuPainPointerPressed(object sender, PointerRoutedEventArgs e)
	{
		MenuPain.Visibility = Visibility.Collapsed;
	}

	private void Menu_Click(object sender, RoutedEventArgs e)
	{
		switch (MenuPain.Visibility)
		{
			case Visibility.Visible:
				MenuPain.Visibility = Visibility.Collapsed;
				DevPain.Visibility = Visibility.Collapsed;
				break;

			case Visibility.Collapsed:
				MenuPain.Visibility = Visibility.Visible;
				VM.Update();
				break;
		}
	}

	[WinRT.DynamicWindowsRuntimeCast(typeof(OverlappedPresenter))]
	private void Minimize_Click(object sender, RoutedEventArgs e)
	{
		if (this.AppWindow.Presenter is OverlappedPresenter presenter)
			presenter.Minimize();
	}

	private void Close_Click(object sender, RoutedEventArgs e) => this.Close();

	#endregion

	private void OnClosed(object sender, WindowEventArgs args)
	{
		WindowLocationHelper.Save(this);
		VM.Close();
		_sizeToContentHandler?.Dispose();
		_titleBarHandler?.Dispose();
	}

	#region Dev

	private void PrepareMenuAppTitle()
	{
		MenuAppTitle.PointerPressed += OnMenuAppTitlePointerPressed;
	}

	private int _count = 0;
	private const int _requiredCount = 3;

	private void OnMenuAppTitlePointerPressed(object sender, PointerRoutedEventArgs e)
	{
		if (++_count >= _requiredCount)
		{
			_count = 0;
			DevPain.Visibility = Visibility.Visible;
		}
	}

	private static void SetCulture(string cultureName)
	{
		if (string.IsNullOrWhiteSpace(cultureName))
			return;

		try
		{
			var culture = CultureInfo.GetCultureInfo(cultureName, predefinedOnly: true);

			System.Threading.Thread.CurrentThread.CurrentCulture = culture;
			System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
		}
		catch (CultureNotFoundException)
		{
		}
	}

	#endregion
}