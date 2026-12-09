using MZikmund.Web.Core.Services;

namespace MZikmund.Shared.Tests.Blog;

public class MarkdownHeadingTests
{
	private readonly MarkdownConverter _converter = new();

	[Fact]
	public void TopLevelHeadingsAreDemotedBelowThePageTitle()
	{
		var html = _converter.ToHtml("# Setup\r\rText\r\r## Details\r\r# Usage");

		Assert.DoesNotContain("<h1", html, StringComparison.Ordinal);
		Assert.Contains("<h2 id=\"setup\">Setup</h2>", html, StringComparison.Ordinal);
		Assert.Contains("<h3 id=\"details\">Details</h3>", html, StringComparison.Ordinal);
		Assert.Contains("<h2 id=\"usage\">Usage</h2>", html, StringComparison.Ordinal);
	}

	[Fact]
	public void HeadingsAreKeptWhenThePostStartsAtLevelTwo()
	{
		var html = _converter.ToHtml("## Setup\r\r### Details");

		Assert.Contains("<h2 id=\"setup\">Setup</h2>", html, StringComparison.Ordinal);
		Assert.Contains("<h3 id=\"details\">Details</h3>", html, StringComparison.Ordinal);
	}

	[Fact]
	public void SourceLinePreviewDemotesTopLevelHeadingsToo()
	{
		var html = _converter.ToHtmlWithSourceLines("# Setup");

		Assert.DoesNotContain("<h1", html, StringComparison.Ordinal);
		Assert.Contains("<h2", html, StringComparison.Ordinal);
	}
}
