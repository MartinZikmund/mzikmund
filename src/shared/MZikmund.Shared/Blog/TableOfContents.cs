using System.Text.RegularExpressions;

namespace MZikmund.Shared.Blog;

/// <summary>
/// Server-side twin of TableOfContents.ts, so the article layout does not shift once the script runs.
/// </summary>
public static partial class TableOfContents
{
	public const int MinimumHeadings = 2;

	public static bool HasEnoughHeadings(string html) =>
		!string.IsNullOrEmpty(html) && TocHeadingRegex().Count(html) >= MinimumHeadings;

	[GeneratedRegex(@"<h[234][\s>]", RegexOptions.IgnoreCase)]
	private static partial Regex TocHeadingRegex();
}
