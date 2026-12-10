using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Tests.Features.Search;

public class MarkdownPlainTextTests
{
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   \n")]
	public void Extract_ReturnsEmptyForNoContent(string? markdown) =>
		Assert.Equal("", MarkdownPlainText.Extract(markdown));

	[Fact]
	public void Extract_KeepsProseAndDropsFormatting()
	{
		var text = MarkdownPlainText.Extract("Some **bold** and _italic_ text with a [link](https://example.com).");

		Assert.Equal("Some bold and italic text with a link.", text);
	}

	[Fact]
	public void Extract_CollapsesWhitespaceAndJoinsParagraphs()
	{
		var text = MarkdownPlainText.Extract("First   line\nstill first.\n\nSecond paragraph.");

		Assert.Equal("First line still first. Second paragraph.", text);
	}

	[Fact]
	public void Extract_SeparatesHeadingsFromTheTextBelow()
	{
		var text = MarkdownPlainText.Extract("## Getting started\n\nInstall the package.");

		Assert.Equal("Getting started · Install the package.", text);
	}

	[Fact]
	public void Extract_DropsFencedCode()
	{
		var text = MarkdownPlainText.Extract("Before.\n\n```csharp\nvar secretIdentifier = 1;\n```\n\nAfter.");

		Assert.Equal("Before. After.", text);
	}

	[Fact]
	public void Extract_DropsIndentedCode()
	{
		var text = MarkdownPlainText.Extract("Before.\n\n    var secretIdentifier = 1;\n\nAfter.");

		Assert.Equal("Before. After.", text);
	}

	[Fact]
	public void Extract_DropsInlineCode()
	{
		var text = MarkdownPlainText.Extract("Call `DoSecretThing()` now.");

		Assert.DoesNotContain("DoSecretThing", text);
		Assert.Equal("Call now.", text);
	}

	[Theory]
	[InlineData("Before.\n\nhttps://gist.github.com/MartinZikmund/0123456789abcdef\n\nAfter.")]
	[InlineData("Before.\r\n\r\nhttps://gist.github.com/MartinZikmund/0123456789abcdef\r\n\r\nAfter.")]
	[InlineData("Before.\n\n  https://gist.github.com/MartinZikmund/0123456789abcdef  \n\nAfter.")]
	public void Extract_DropsGistEmbedLines(string markdown) =>
		Assert.Equal("Before. After.", MarkdownPlainText.Extract(markdown));

	[Fact]
	public void Extract_DropsImagesBareUrlsAndHtml()
	{
		var text = MarkdownPlainText.Extract(
			"Look: ![alt text](https://example.com/a.png) and https://example.com/page and <span class=\"x\">inline</span>.\n\n<div>block html</div>\n\nDone.");

		Assert.Equal("Look: and and inline. Done.", text);
	}

	[Fact]
	public void Extract_ReadsListsQuotesAndTables()
	{
		var text = MarkdownPlainText.Extract("- one\n- two\n\n> quoted\n\n| A | B |\n|---|---|\n| c | d |");

		Assert.Equal("one two quoted A · B · c · d ·", text);
	}

	[Fact]
	public void Extract_DecodesEntities() =>
		Assert.Equal("Tom & Jerry", MarkdownPlainText.Extract("Tom &amp; Jerry"));
}
