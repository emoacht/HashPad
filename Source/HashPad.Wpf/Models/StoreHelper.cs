using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Windows.Networking.Connectivity;
using Windows.Services.Store;
using WinRT.Interop;

namespace HashPad.Models;

internal static class StoreHelper
{
	/// <summary>
	/// Checks if updated packages are available.
	/// </summary>
	/// <returns>True if available</returns>
	/// <remarks>
	/// If the packages are installed locally or published but as Package flights, this method
	/// will not work correctly.
	/// </remarks>
	public static async Task<bool> CheckUpdateAsync()
	{
		if (!PlatformInfo.IsPackaged || !NetworkInterface.GetIsNetworkAvailable())
			return false;

		var cost = NetworkInformation.GetInternetConnectionProfile()?.GetConnectionCost();
		Debug.WriteLine($"COST {cost.NetworkCostType}");
		if (cost is not { NetworkCostType: NetworkCostType.Unrestricted })
			return false;

		var context = StoreContext.GetDefault();

		try
		{
			var updates = await context.GetAppAndOptionalStorePackageUpdatesAsync();
			return (updates.Count > 0);
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// Proceeds to download and install updated packages.
	/// </summary>
	/// <param name="window">Owner window</param>
	/// <returns>
	/// <para>success: True if successfully finished downloading and installing</para>
	/// <para>message: Information on downloading or installing</para>
	/// </returns>
	public static async Task<(bool success, string message)> ProceedUpdateAsync(Window window)
	{
		ArgumentNullException.ThrowIfNull(window);

		if (!PlatformInfo.IsPackaged || !NetworkInterface.GetIsNetworkAvailable())
			return (false, null);

		var context = StoreContext.GetDefault();

		try
		{
			var updates = await context.GetAppAndOptionalStorePackageUpdatesAsync();
			if (updates.Count == 0)
				return (false, null);

			SetOwnerWindow(context, window);

			var result = await context.RequestDownloadAndInstallStorePackageUpdatesAsync(updates);
			return ((result.OverallState is StorePackageUpdateState.Completed), result.OverallState.ToString());
		}
		catch (Exception ex)
		{
			return (false, ex.HResult.ToString());
		}
	}

	private static void SetOwnerWindow(StoreContext context, Window window)
	{
		var handle = new WindowInteropHelper(window).Handle;
		InitializeWithWindow.Initialize(context, handle);
	}
}