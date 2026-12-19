using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;

using HashPad.Models;
using HashPad.Views;

namespace HashPad;

public partial class App : Application
{
	public Window MainWindow { get; private set; }

	public App()
	{
		this.UnhandledException += (_, e) => Log(nameof(Application), e.Message, e.Exception);
		AppDomain.CurrentDomain.UnhandledException += (_, e) => Log(nameof(AppDomain), e.IsTerminating, e.ExceptionObject as Exception);
		TaskScheduler.UnobservedTaskException += (_, e) => Log(nameof(TaskScheduler), e.Observed, e.Exception?.Flatten());

		InitializeComponent();
	}

	/// <summary>
	/// Invoked when the application is launched.
	/// </summary>
	/// <param name="args">Details about the launch request and process.</param>
	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		if (ShortcutManager.Check(Environment.GetCommandLineArgs()))
		{
			this.Exit();
			return;
		}

		MainWindow = new MainWindow();
		MainWindow.Activate();
	}

	#region Log

	internal static void Log(string sender, object message, Exception ex)
	{
		var fileName = $"hashpad_log.txt";
		var filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), fileName);
		File.AppendAllText(filePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {sender}: {message}\r\n{ex}\r\n");
	}

	#endregion
}