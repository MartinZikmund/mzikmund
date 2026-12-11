namespace MZikmund.DataContracts.Apps;

/// <summary>
/// An app from the website's Apps section.
/// </summary>
public record AppDto
{
	/// <summary>
	/// Route segment of the app's page, e.g. <c>Stopwatch</c>.
	/// </summary>
	public required string Slug { get; init; }

	public required string Name { get; init; }

	public required string Tagline { get; init; }

	/// <summary>
	/// The app's brand color as <c>#rrggbb</c>.
	/// </summary>
	public required string AccentColor { get; init; }

	/// <summary>
	/// Site-relative icon URL, e.g. <c>/apps/stopwatch/icon.png</c>; <c>null</c> when the app shows a monogram.
	/// </summary>
	public string? IconUrl { get; init; }

	/// <summary>
	/// Site-relative URL of the app's page on the website.
	/// </summary>
	public required string PageUrl { get; init; }

	public required IReadOnlyList<string> Platforms { get; init; }

	public required IReadOnlyList<AppStoreLinkDto> StoreLinks { get; init; }

	/// <summary>
	/// A WebAssembly build that runs in the browser, when the app has one.
	/// </summary>
	public string? LiveDemoUrl { get; init; }
}
