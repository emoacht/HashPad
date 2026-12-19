using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Threading;

namespace HashPad.Models.Shell;

/// <summary>
/// COM definitions and operations for shortcuts and jump lists
/// </summary>
internal static partial class ShellHelper
{
	#region COM

	// The declaration order must be the same as the original interface.
	// The methods with "Undefined" are declared only to maintain the order and alignment.
	[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
	[Guid("000214F9-0000-0000-C000-000000000046")]
	internal partial interface IShellLink
	{
		void GetPath(
			[Out, MarshalUsing(CountElementName = nameof(cchMaxPath))] char[] pszFile,
			int cchMaxPath,
			ref WIN32_FIND_DATAW pfd,
			uint fFlags);

		void GetIDList_Undefined();
		void SetIDList_Undefined();

		void GetDescription(
			[Out, MarshalUsing(CountElementName = nameof(cchMaxName))] char[] pszName,
			int cchMaxName);
		void SetDescription(string pszName);

		void GetWorkingDirectory_Undefined();
		void SetWorkingDirectory_Undefined();

		void GetArguments(
			[Out, MarshalUsing(CountElementName = nameof(cchMaxPath))] char[] pszArgs,
			int cchMaxPath);
		void SetArguments(string pszArgs);

		void GetHotkey_Undefined();
		void SetHotkey_Undefined();
		void GetShowCmd_Undefined();
		void SetShowCmd_Undefined();

		void GetIconLocation(
			[Out, MarshalUsing(CountElementName = nameof(cchIconPath))] char[] pszIconPath,
			int cchIconPath,
			out int piIcon);
		void SetIconLocation(
			string pszIconPath,
			int iIcon);

		void SetRelativePath_Undefined();
		void Resolve_Undefined();

		void SetPath(string pszFile);
	}

	[GeneratedComInterface]
	[Guid("0000010C-0000-0000-C000-000000000046")]
	internal partial interface IPersist
	{
		void GetClassID_Undefined();
	}

	[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
	[Guid("0000010B-0000-0000-C000-000000000046")]
	internal partial interface IPersistFile : IPersist
	{
		void IsDirty_Undefined();

		void Load(string pszFileName, int dwMode);
		void Save(string pszFileName, [MarshalAs(UnmanagedType.Bool)] bool fRemember);
	}

	[GeneratedComInterface]
	[Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
	internal partial interface IPropertyStore
	{
		void GetCount_Undefined();
		void GetAt_Undefined();

		void GetValue(in PropertyKey key, out PropVariant pv);
		void SetValue(in PropertyKey key, in PropVariant pv);

		void Commit();
	}

	[GeneratedComInterface]
	[Guid("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9")]
	internal partial interface IObjectArray
	{
		void GetCount_Undefined();
		void GetAt_Undefined();
	}

	[GeneratedComInterface]
	[Guid("5632B1A4-E38A-400A-928A-D4CD63230295")]
	internal partial interface IObjectCollection : IObjectArray
	{
		void AddObject(IShellLink punk); // IUnknown

		void AddFromArray_Undefined();
		void RemoveObjectAt_Undefined();
		void Clear_Undefined();
	}

	[GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
	[Guid("6332DEBF-87B5-4670-90C0-5E57B408A49E")]
	internal partial interface ICustomDestinationList
	{
		void SetAppID_Undefined();

		// The removed destinations are not used, so ppv is received as a raw pointer.
		// It must be released with Marshal.Release.
		void BeginList(out uint pcMinSlots, in Guid riid, out nint ppv);

		void AppendCategory_Undefined();
		void AppendKnownCategory_Undefined();

		void AddUserTasks(IObjectArray poa);

		void CommitList();

		void GetRemovedDestinations_Undefined();
		void DeleteList_Undefined();

		void AbortList();
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)] // 592 bytes in total
	internal struct WIN32_FIND_DATAW
	{
		public uint dwFileAttributes;
		public FILETIME ftCreationTime;
		public FILETIME ftLastAccessTime;
		public FILETIME ftLastWriteTime;
		public uint nFileSizeHigh;
		public uint nFileSizeLow;
		public uint dwReserved0;
		public uint dwReserved1;
		public WCharArray260 cFileName;
		public WCharArray14 cAlternateFileName;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct FILETIME
	{
		public uint dwLowDateTime;
		public uint dwHighDateTime;
	}

	[InlineArray(260)] // MAX_PATH
	internal struct WCharArray260
	{
		private ushort element0;
	}

	[InlineArray(14)]
	internal struct WCharArray14
	{
		private ushort element0;
	}

	[StructLayout(LayoutKind.Sequential, Pack = 4)]
	internal readonly struct PropertyKey
	{
		public readonly Guid FormatId;
		public readonly int PropertyId;

		public PropertyKey(string formatId, int propertyId)
		{
			FormatId = new Guid(formatId);
			PropertyId = propertyId;
		}
	}

	[LibraryImport("Ole32.dll")]
	private static partial int CoCreateInstance(in Guid rclsid, nint pUnkOuter, uint dwClsContext, in Guid riid, out nint ppv);

	private static readonly Guid CLSID_ShellLink = new("00021401-0000-0000-C000-000000000046");
	private static readonly Guid CLSID_DestinationList = new("77F10CF0-3DB5-4966-B520-B7C54FD35ED6");
	private static readonly Guid CLSID_EnumerableObjectCollection = new("2D3468C1-36A7-43B6-AC24-D3F02FD9607A");

	private static readonly Guid IID_IShellLink = new("000214F9-0000-0000-C000-000000000046");
	private static readonly Guid IID_ICustomDestinationList = new("6332DEBF-87B5-4670-90C0-5E57B408A49E");
	private static readonly Guid IID_IObjectCollection = new("5632B1A4-E38A-400A-928A-D4CD63230295");
	private static readonly Guid IID_IObjectArray = new("92CA9DCD-5622-4BBA-A805-5E9F541BD8C9");

	/// <summary>
	/// Property key of Title
	/// </summary>
	/// <remarks>
	/// Name = System.Title
	/// ShellPKey = PKEY_Title
	/// FormatID = F29F85E0-4FF9-1068-AB91-08002B27B3D9
	/// PropID = 2
	/// Type = String (VT_LPWSTR)
	/// </remarks>
	private static readonly PropertyKey TitleKey = new("{F29F85E0-4FF9-1068-AB91-08002B27B3D9}", 2);

	private const uint CLSCTX_INPROC_SERVER = 0x1;
	private const uint SLGP_RAWPATH = 0x4;
	private const int STGM_READ = 0;
	private const int MAX_PATH = 260;
	private const int MAX_PATH_BUFFER = 32768;
	private const int INFOTIPSIZE = 1024;

	#endregion

	#region PROPVARIANT

	/// <summary>
	/// PROPVARIANT structure (only for VT_LPWSTR)
	/// </summary>
	/// <remarks>This structure must be released with <see cref="PropVariantClear"/> after use.</remarks>
	[StructLayout(LayoutKind.Sequential)]
	internal struct PropVariant
	{
		public ushort valueType;
		public ushort reserved1; // For alignment
		public ushort reserved2; // For alignment
		public ushort reserved3; // For alignment
		public nint value;
		public nint padding; // For alignment
	}

	/// <summary>
	/// Initializes PROPVARIANT with string (only for VT_LPWSTR).
	/// </summary>
	private static PropVariant InitPropVariantFromString(string value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new PropVariant
		{
			valueType = (ushort)VarEnum.VT_LPWSTR,
			value = Marshal.StringToCoTaskMemUni(value),
		};
	}

	/// <summary>
	/// Gets string from PROPVARIANT (only for VT_LPWSTR or VT_EMPTY).
	/// </summary>
	private static string PropVariantToString(in PropVariant pv)
	{
		return (VarEnum)pv.valueType switch
		{
			VarEnum.VT_LPWSTR => Marshal.PtrToStringUni(pv.value) ?? string.Empty,
			VarEnum.VT_EMPTY => string.Empty,
			_ => throw new InvalidOperationException("PropVariant's valueType must be VT_LPWSTR or VT_EMPTY.")
		};
	}

	[LibraryImport("Ole32.dll")]
	private static partial int PropVariantClear(ref PropVariant pvar);

	#endregion

	#region Create

	private static readonly StrategyBasedComWrappers _comWrappers = new();

	private static T CreateInstance<T>(in Guid clsid, in Guid iid) where T : class
	{
		if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
			throw new InvalidOperationException("This method must be called on STA thread.");

		var error = CoCreateInstance(in clsid, 0, CLSCTX_INPROC_SERVER, in iid, out var ppv);
		Marshal.ThrowExceptionForHR(error);
		try
		{
			return (T)_comWrappers.GetOrCreateObjectForComInstance(ppv, CreateObjectFlags.UniqueInstance);
		}
		finally
		{
			Marshal.Release(ppv); // The wrapper holds its own reference.
		}
	}

	/// <summary>
	/// Creates new IShellLink object.
	/// </summary>
	/// <remarks>The calling thread must be initialized as STA. UI thread of WinUI is already STA.</remarks>
	public static IShellLink CreateShellLink() => CreateInstance<IShellLink>(in CLSID_ShellLink, in IID_IShellLink);

	#endregion

	#region Shortcut

	/// <summary>
	/// Loads a shortcut file.
	/// </summary>
	public static void Load(IShellLink link, string shortcutPath) => ((IPersistFile)link).Load(shortcutPath, STGM_READ);

	/// <summary>
	/// Saves a shortcut file.
	/// </summary>
	public static void Save(IShellLink link, string shortcutPath) => ((IPersistFile)link).Save(shortcutPath, true);

	private static string BufferToString(char[] buffer)
	{
		var span = buffer.AsSpan();
		var end = span.IndexOf('\0');
		if (end < 0)
			end = 0; // Fallback if null terminator is not found.

		return new string(span.Slice(0, end));
	}

	public static string GetTargetPath(IShellLink link)
	{
		var buffer = new char[MAX_PATH_BUFFER];
		var findData = new WIN32_FIND_DATAW();
		link.GetPath(buffer, buffer.Length, ref findData, SLGP_RAWPATH);

		return BufferToString(buffer);
	}

	public static string GetDescription(IShellLink link)
	{
		var buffer = new char[INFOTIPSIZE];
		link.GetDescription(buffer, buffer.Length);

		return BufferToString(buffer);
	}

	public static string GetArguments(IShellLink link)
	{
		var buffer = new char[MAX_PATH_BUFFER];
		link.GetArguments(buffer, buffer.Length);

		return BufferToString(buffer);
	}

	public static (string path, int index) GetIconLocation(IShellLink link)
	{
		var buffer = new char[MAX_PATH];
		link.GetIconLocation(buffer, buffer.Length, out int index);

		return (BufferToString(buffer), index);
	}

	public static string GetTitle(IShellLink link)
	{
		var store = (IPropertyStore)link;
		store.GetValue(in TitleKey, out var pv);
		try
		{
			return PropVariantToString(in pv);
		}
		finally
		{
			PropVariantClear(ref pv);
		}
	}

	public static void SetTitle(IShellLink link, string title)
	{
		var store = (IPropertyStore)link;
		var pv = InitPropVariantFromString(title);
		try
		{
			store.SetValue(in TitleKey, in pv);
			store.Commit();
		}
		finally
		{
			PropVariantClear(ref pv);
		}
	}

	#endregion

	#region Jump list

	/// <summary>
	/// Applies jump tasks of jump list (equivalent to JumpList.Apply).
	/// </summary>
	/// <remarks>The calling thread must be initialized as STA. UI thread of WinUI is already STA.</remarks>
	public static void Apply(IEnumerable<IShellLink> links)
	{
		var collection = CreateInstance<IObjectCollection>(in CLSID_EnumerableObjectCollection, in IID_IObjectCollection);
		foreach (var link in links)
			collection.AddObject(link);

		var destinationList = CreateInstance<ICustomDestinationList>(in CLSID_DestinationList, in IID_ICustomDestinationList);

		destinationList.BeginList(out _, in IID_IObjectArray, out var removed);
		if (removed != 0)
			Marshal.Release(removed); // Removed destinations are not used.

		try
		{
			destinationList.AddUserTasks(collection);
			destinationList.CommitList();
		}
		catch
		{
			destinationList.AbortList();
			throw;
		}
	}

	#endregion
}