using MZikmund.Shared.Blog;
using MZikmund.Web.Core.Services;

namespace MZikmund.Shared.Tests.Blog;

public class MarkdownImageTests
{
	private readonly MarkdownConverter _converter = new();

	[Fact]
	public void FigureWrapsOnlyItsImageAndCaption()
	{
		var markdown = $"Intro\r\r{MarkdownImage.Figure("Alt", "https://example.com/a.png")}\r\rBetween\r\r{MarkdownImage.Figure("Other", "https://example.com/b.png")}\r\rOutro";

		var html = _converter.ToHtml(markdown);

		Assert.Equal(2, CountOf(html, "<figure"));
		Assert.Equal(2, CountOf(html, "</figure>"));
		var firstFigure = html[html.IndexOf("<figure", StringComparison.Ordinal)..(html.IndexOf("</figure>", StringComparison.Ordinal))];
		Assert.Contains("https://example.com/a.png", firstFigure, StringComparison.Ordinal);
		Assert.Contains("<figcaption", firstFigure, StringComparison.Ordinal);
		Assert.DoesNotContain("Between", firstFigure, StringComparison.Ordinal);
		Assert.True(html.LastIndexOf("</figure>", StringComparison.Ordinal) < html.IndexOf("Outro", StringComparison.Ordinal));
	}

	private static int CountOf(string text, string value) => text.Split(value).Length - 1;
}
