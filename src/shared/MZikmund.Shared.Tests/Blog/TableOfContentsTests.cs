using MZikmund.Shared.Blog;

namespace MZikmund.Shared.Tests.Blog;

public class TableOfContentsTests
{
	[Theory]
	[InlineData("<p>No headings</p>", false)]
	[InlineData("<h2 id=\"a\">A</h2><p>Text</p>", false)]
	[InlineData("<h2 id=\"a\">A</h2><h3 id=\"b\">B</h3>", true)]
	[InlineData("<h3>A</h3><h4 class=\"x\">B</h4>", true)]
	[InlineData("<h1>A</h1><h5>B</h5><header>C</header>", false)]
	public void HasEnoughHeadingsMatchesTheClientScript(string html, bool expected) =>
		Assert.Equal(expected, TableOfContents.HasEnoughHeadings(html));
}
