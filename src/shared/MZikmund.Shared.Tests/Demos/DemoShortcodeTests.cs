using MZikmund.Shared.Demos;
using MZikmund.Web.Core.Services;

namespace MZikmund.Shared.Tests.Demos;

public class DemoShortcodeTests
{
	private static readonly DemoEmbedOptions Options = new()
	{
		BaseUrl = "https://cdn.mzikmund.dev/demos/abc123/",
		AllowedHosts = ["apps.example.com"],
		DownloadSizeMb = 4,
	};

	private readonly MarkdownConverter _converter = new(Options);

	[Fact]
	public void NamedDemoRendersClickToLoadPlaceholder()
	{
		var html = _converter.ToHtml("Intro\r\r[demo name=\"theming\" height=\"500\"]\r\rOutro");

		Assert.Contains("class=\"demo-embed\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-src=\"https://cdn.mzikmund.dev/demos/abc123/?demo=theming\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-theme=\"true\"", html, StringComparison.Ordinal);
		Assert.Contains("--demo-height: 500px", html, StringComparison.Ordinal);
		Assert.Contains(DemoCatalog.Find("theming")!.Title, html, StringComparison.Ordinal);
		Assert.Contains("about 4 MB", html, StringComparison.Ordinal);
		Assert.DoesNotContain("<iframe", html, StringComparison.Ordinal);
		Assert.Contains("<p>Intro</p>", html, StringComparison.Ordinal);
		Assert.Contains("<p>Outro</p>", html, StringComparison.Ordinal);
	}

	[Fact]
	public void NoScriptFallbackLinkOpensTheDemo()
	{
		var html = _converter.ToHtml("[demo name=\"layout\"]");

		Assert.Contains("href=\"https://cdn.mzikmund.dev/demos/abc123/?demo=layout\"", html, StringComparison.Ordinal);
		Assert.Contains("rel=\"noopener\"", html, StringComparison.Ordinal);
		Assert.Matches("<button[^>]*demo-embed__run[^>]*hidden", html);
	}

	[Fact]
	public void CatalogHeightIsTheDefault()
	{
		var html = _converter.ToHtml("[demo name=\"easing\"]");

		Assert.Contains($"--demo-height: {DemoCatalog.Find("easing")!.Height}px", html, StringComparison.Ordinal);
	}

	[Fact]
	public void NameLookupIgnoresCase()
	{
		var html = _converter.ToHtml("[demo name=\"Theming\"]");

		Assert.Contains("?demo=theming\"", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AttributesAreHtmlEncoded()
	{
		var html = _converter.ToHtml("[demo name=\"theming\" title=\"Tom &amp; <script>alert('x')</script>\"]");

		Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
		Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
	}

	[Fact]
	public void SingleQuotedValuesAreAccepted()
	{
		var html = _converter.ToHtml("[demo name='layout' title='A \"quoted\" title']");

		Assert.Contains("A &quot;quoted&quot; title", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AllowListedSourceIsEmbedded()
	{
		var html = _converter.ToHtml("[demo src=\"https://apps.example.com/calc/?a=1&b=2\" title=\"Calculator\"]");

		Assert.Contains("data-demo-src=\"https://apps.example.com/calc/?a=1&amp;b=2\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-theme=\"false\"", html, StringComparison.Ordinal);
		Assert.Contains("Calculator", html, StringComparison.Ordinal);
	}

	[Fact]
	public void DemosBaseHostIsAllowedImplicitly()
	{
		var html = _converter.ToHtml("[demo src=\"https://cdn.mzikmund.dev/other-app/\"]");

		Assert.Contains("data-demo-src=\"https://cdn.mzikmund.dev/other-app/\"", html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("https://evil.example.org/")]
	[InlineData("https://apps.example.com.evil.org/")]
	[InlineData("http://apps.example.com/")]
	[InlineData("javascript:alert(1)")]
	[InlineData("//apps.example.com/")]
	public void SourceOutsideTheAllowListIsRejected(string src)
	{
		var html = _converter.ToHtml($"[demo src=\"{src}\"]");

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-src", html, StringComparison.Ordinal);
		Assert.DoesNotContain("href=", html, StringComparison.Ordinal);
	}

	[Fact]
	public void UnknownDemoRendersNotice()
	{
		var html = _converter.ToHtml("[demo name=\"nope<b>\"]");

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.Contains("nope&lt;b&gt;", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-src", html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("[demo]")]
	[InlineData("[demo name=\"theming\" src=\"https://apps.example.com/\"]")]
	[InlineData("[demo name=\"theming\" heigth=\"300\"]")]
	[InlineData("[demo name=\"theming\" height=\"tall\"]")]
	public void InvalidShortcodesRenderNotice(string markdown)
	{
		var html = _converter.ToHtml(markdown);

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-src", html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("50", 200)]
	[InlineData("5000", 1200)]
	public void HeightIsClamped(string height, int expected)
	{
		var html = _converter.ToHtml($"[demo name=\"theming\" height=\"{height}\"]");

		Assert.Contains($"--demo-height: {expected}px", html, StringComparison.Ordinal);
	}

	[Fact]
	public void NamedDemoWithoutBaseUrlRendersNotice()
	{
		MarkdownConverter converter = new();

		var html = converter.ToHtml("[demo name=\"theming\"]");

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("```\r[demo name=\"theming\"]\r```")]
	[InlineData("    [demo name=\"theming\"]")]
	[InlineData("See [demo name=\"theming\"] here")]
	[InlineData("`[demo name=\"theming\"]`")]
	public void ShortcodeOutsideItsOwnLineIsLeftAlone(string markdown)
	{
		var html = _converter.ToHtml(markdown);

		Assert.DoesNotContain("demo-embed", html, StringComparison.Ordinal);
	}

	[Fact]
	public void LinkReferenceStartingWithDemoStillWorks()
	{
		var html = _converter.ToHtml("[demo]: https://example.com\r\rSee [demo].");

		Assert.Contains("href=\"https://example.com\"", html, StringComparison.Ordinal);
		Assert.DoesNotContain("demo-embed", html, StringComparison.Ordinal);
	}

	[Fact]
	public void SourceLinePreviewTagsThePlaceholder()
	{
		var html = _converter.ToHtmlWithSourceLines("Intro\r\r[demo name=\"theming\"]");

		Assert.Matches("<figure[^>]*data-line=\"2\"[^>]*class=\"demo-embed\"|<figure[^>]*class=\"demo-embed\"[^>]*data-line=\"2\"", html);
	}

	[Fact]
	public void PlainTextSkipsThePlaceholderMarkup()
	{
		var text = _converter.ToPlainText("[demo name=\"theming\"]");

		Assert.DoesNotContain("<", text, StringComparison.Ordinal);
	}
}
