namespace MZikmund.Shared.Blog;

public static class MarkdownImage
{
	/// <summary>
	/// Builds a Markdig figure: the opening <c>^^^</c> fence is required, a lone <c>^^^ caption</c> opens a figure that never closes.
	/// </summary>
	public static string Figure(string altText, string url, string newLine = "\r") =>
		$"^^^{newLine}![{altText}]({url}){newLine}^^^ {altText}";
}
