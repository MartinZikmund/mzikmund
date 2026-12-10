using System.Runtime.InteropServices.JavaScript;

namespace MZikmund.Demos;

/// <summary>
/// What the embedding page asked for: <c>?demo=easing&amp;theme=dark</c>.
/// </summary>
public sealed record HostQuery(string? Demo, ElementTheme Theme)
{
	public static HostQuery Read()
	{
		var search = JSHost.GlobalThis.GetPropertyAsJSObject("location")?.GetPropertyAsString("search") ?? "";
		return Parse(search);
	}

	public static HostQuery Parse(string search)
	{
		string? demo = null;
		var theme = ElementTheme.Default;
		foreach (var pair in search.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			var parts = pair.Split('=', 2);
			var value = parts.Length == 2 ? Uri.UnescapeDataString(parts[1].Replace('+', ' ')) : "";
			switch (parts[0])
			{
				case "demo":
					demo = value;
					break;
				case "theme":
					theme = ParseTheme(value);
					break;
			}
		}

		return new(demo, theme);
	}

	public static ElementTheme ParseTheme(string value) => value switch
	{
		"dark" => ElementTheme.Dark,
		"light" => ElementTheme.Light,
		_ => ElementTheme.Default,
	};
}

internal static partial class HostInterop
{
	[JSImport("globalThis.mzDemos.listenForTheme")]
	internal static partial void ListenForTheme([JSMarshalAs<JSType.Function<JSType.String>>] Action<string> callback);
}
