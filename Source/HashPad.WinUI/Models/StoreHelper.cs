using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using Microsoft.UI;
using Windows.Networking.Connectivity;
using Windows.Services.Store;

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
	/// <param name="windowId">Identifier for owner window</param>
	/// <returns>
	/// <para>success: True if successfully finished downloading and installing</para>
	/// <para>message: Information on downloading or installing</para>
	/// </returns>
	// Changed for migration.
	public static async Task<(bool success, string message)> ProceedUpdateAsync(WindowId windowId)
	{
		ArgumentNullException.ThrowIfNull(windowId);

		if (!PlatformInfo.IsPackaged || !NetworkInterface.GetIsNetworkAvailable())
			return (false, null);

		var context = StoreContext.GetDefault();

		try
		{
			var updates = await context.GetAppAndOptionalStorePackageUpdatesAsync();
			if (updates.Count == 0)
				return (false, null);

			SetOwnerWindow(context, windowId);

			var result = await context.RequestDownloadAndInstallStorePackageUpdatesAsync(updates);
			return ((result.OverallState is StorePackageUpdateState.Completed), result.OverallState.ToString());
		}
		catch (Exception ex)
		{
			return (false, ex.HResult.ToString());
		}
	}

	// Changed for migration.
	private static void SetOwnerWindow(StoreContext context, WindowId windowId)
	{
		nint handle = Win32Interop.GetWindowFromWindowId(windowId);
		WinRT.Interop.InitializeWithWindow.Initialize(context, handle);
	}
}