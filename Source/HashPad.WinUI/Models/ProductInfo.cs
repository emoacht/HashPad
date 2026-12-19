using System;
using System.Reflection;

namespace HashPad.Models;

public static class ProductInfo
{
	// Changed for migration.
	static ProductInfo()
	{
		var assembly = typeof(ProductInfo).Assembly;

		Version = assembly.GetName().Version;
		Product = assembly.GetAttribute<AssemblyProductAttribute>().Product;
		Title = assembly.GetAttribute<AssemblyTitleAttribute>().Title;
		Location = Environment.ProcessPath ?? string.Empty;
	}

	public static Version Version { get; }
	public static string Product { get; }
	public static string Title { get; }

	internal static string Location { get; }

	private static TAttribute GetAttribute<TAttribute>(this Assembly assembly) where TAttribute : Attribute =>
		(TAttribute)Attribute.GetCustomAttribute(assembly, typeof(TAttribute));
}