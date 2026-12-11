using System.Text.RegularExpressions;
using MZikmund.Shared.Demos;
using MZikmund.Web.Core.Services;

namespace MZikmund.Shared.Tests.Demos;

public class DemoShortcodeTests
{
	private static readonly DemoEmbedOptions Options = new()
	{
		BaseUrl = "https://cdn.mzikmund.dev/demos/",
		DownloadSizeMb = 4,
	};

	private const string ThemingSource = "https://example.com/mzikmund-demos/tree/abc123/src/MZikmund.Demos/Demos/Theming";

	private static readonly DemoCatalog Catalog = new(
	[
		new("theming", "Fluent controls and theming", "Real WinUI controls.", 460, ThemingSource),
		new("easing", "Easing function playground", "Pick an easing function.", 370),
		new("layout", "Layout playground", "Tweak StackPanel and Grid.", 412, null, 9.5),
		new("unsafe-source", "Unsafe source", "", 300, "javascript:alert(1)"),
		new("hello-uno", "Hello, Uno", "A tiny standalone app.", 320, HelloSource, 7.5, DemoKind.App),
		new("odd name", "Odd", "", 300, null, null, DemoKind.App),
	]);

	private const string HelloSource = "https://example.com/mzikmund-demos/tree/abc123/standalone/hello-uno";

	private readonly MarkdownConverter _converter = new(Options, new FixedCatalogProvider(Catalog));

	[Fact]
	public void NamedDemoRendersClickToLoadPlaceholder()
	{
		var html = _converter.ToHtml("Intro\r\r[demo name=\"theming\" height=\"500\"]\r\rOutro");

		Assert.Contains("class=\"demo-embed\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-src=\"https://cdn.mzikmund.dev/demos/index.html?demo=theming\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-theme=\"true\"", html, StringComparison.Ordinal);
		Assert.Contains("--demo-height: 500px", html, StringComparison.Ordinal);
		Assert.Contains("Fluent controls and theming", html, StringComparison.Ordinal);
		Assert.Contains("about 4 MB", html, StringComparison.Ordinal);
		Assert.DoesNotContain("<iframe", html, StringComparison.Ordinal);
		Assert.Contains("<p>Intro</p>", html, StringComparison.Ordinal);
		Assert.Contains("<p>Outro</p>", html, StringComparison.Ordinal);
	}

	[Fact]
	public void NoScriptFallbackLinkOpensTheDemo()
	{
		var html = _converter.ToHtml("[demo name=\"layout\"]");

		Assert.Contains("href=\"https://cdn.mzikmund.dev/demos/index.html?demo=layout\"", html, StringComparison.Ordinal);
		Assert.Contains("rel=\"noopener\"", html, StringComparison.Ordinal);
		Assert.Matches("<button[^>]*demo-embed__run[^>]*hidden", html);
	}

	[Fact]
	public void CatalogHeightIsTheDefault()
	{
		var html = _converter.ToHtml("[demo name=\"easing\"]");

		Assert.Contains("--demo-height: 370px", html, StringComparison.Ordinal);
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

	[Theory]
	[InlineData("https://cdn.mzikmund.dev/other-app/")]
	[InlineData("https://unexpectedapis.uno/")]
	[InlineData("https://any.example.org/app/")]
	public void AnyHttpsSourceIsEmbedded(string src)
	{
		var html = _converter.ToHtml($"[demo src=\"{src}\"]");

		Assert.Contains($"data-demo-src=\"{src}\"", html, StringComparison.Ordinal);
		Assert.DoesNotContain("demo-embed--error", html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("http://apps.example.com/")]
	[InlineData("javascript:alert(1)")]
	[InlineData("data:text/html,hi")]
	[InlineData("//apps.example.com/")]
	[InlineData("apps.example.com")]
	public void NonHttpsSourceIsRejected(string src)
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
	public void NamedDemoWithoutCatalogRendersNotice()
	{
		MarkdownConverter converter = new(Options, new FixedCatalogProvider(null));

		var html = converter.ToHtml("[demo name=\"theming\"]");

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.Contains("demos.json", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-src", html, StringComparison.Ordinal);
	}

	[Fact]
	public void SrcDemoWithoutCatalogStillWorks()
	{
		MarkdownConverter converter = new(Options, new FixedCatalogProvider(null));

		var html = converter.ToHtml("[demo src=\"https://apps.example.com/calc/\"]");

		Assert.Contains("data-demo-src=\"https://apps.example.com/calc/\"", html, StringComparison.Ordinal);
	}

	[Fact]
	public void ManifestDownloadSizeBeatsTheConfiguredOne()
	{
		var html = _converter.ToHtml("[demo name=\"layout\"]");

		Assert.Contains("about 9.5 MB", html, StringComparison.Ordinal);
	}

	[Fact]
	public void SizeAttributeBeatsTheManifest()
	{
		var html = _converter.ToHtml("[demo name=\"layout\" size=\"3\"]");

		Assert.Contains("about 3 MB", html, StringComparison.Ordinal);
	}

	[Fact]
	public void ManifestSourceUrlRendersViewSourceLink()
	{
		var html = _converter.ToHtml("[demo name=\"theming\"]");

		Assert.Contains($"data-demo-source=\"{ThemingSource}\"", html, StringComparison.Ordinal);
		Assert.Matches($"<a class=\"btn btn--standard demo-embed__source\" href=\"{Regex.Escape(ThemingSource)}\" target=\"_blank\" rel=\"noopener\">.*View source</span></a>", html);
	}

	[Fact]
	public void DemoWithoutSourceUrlHasNoViewSourceLink()
	{
		var html = _converter.ToHtml("[demo name=\"easing\"]");

		Assert.DoesNotContain("demo-embed__source", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-source", html, StringComparison.Ordinal);
	}

	[Fact]
	public void NonHttpsManifestSourceUrlIsDropped()
	{
		var html = _converter.ToHtml("[demo name=\"unsafe-source\"]");

		Assert.Contains("data-demo-src=", html, StringComparison.Ordinal);
		Assert.DoesNotContain("javascript:", html, StringComparison.Ordinal);
		Assert.DoesNotContain("demo-embed__source", html, StringComparison.Ordinal);
	}

	[Fact]
	public void SourceAttributeLinksAnyHttpsAddress()
	{
		var html = _converter.ToHtml("[demo src=\"https://apps.example.com/calc/\" source=\"https://code.example.org/calc?ref=a&b=1\"]");

		Assert.Contains("data-demo-source=\"https://code.example.org/calc?ref=a&amp;b=1\"", html, StringComparison.Ordinal);
		Assert.Contains("href=\"https://code.example.org/calc?ref=a&amp;b=1\"", html, StringComparison.Ordinal);
	}

	[Fact]
	public void SourceAttributeOverridesTheManifest()
	{
		var html = _converter.ToHtml("[demo name=\"theming\" source=\"https://example.com/elsewhere\"]");

		Assert.Contains("data-demo-source=\"https://example.com/elsewhere\"", html, StringComparison.Ordinal);
		Assert.DoesNotContain(ThemingSource, html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("javascript:alert(1)")]
	[InlineData("JavaScript:alert(1)")]
	[InlineData("data:text/html,<b>x</b>")]
	[InlineData("http://code.example.org/")]
	[InlineData("ftp://code.example.org/")]
	[InlineData("//code.example.org/")]
	[InlineData("not a url")]
	public void SourceAttributeMustBeHttps(string source)
	{
		var html = _converter.ToHtml($"[demo src=\"https://apps.example.com/\" source=\"{source}\"]");

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.DoesNotContain("href=", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-source", html, StringComparison.Ordinal);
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

	[Fact]
	public void AppRendersStandalonePlaceholder()
	{
		var html = _converter.ToHtml("[demo app=\"hello-uno\"]");

		Assert.Contains("class=\"demo-embed\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-src=\"https://cdn.mzikmund.dev/demos/standalone/hello-uno/index.html\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-theme=\"true\"", html, StringComparison.Ordinal);
		Assert.Contains("--demo-height: 320px", html, StringComparison.Ordinal);
		Assert.Contains("Hello, Uno", html, StringComparison.Ordinal);
		Assert.Contains("A tiny standalone app.", html, StringComparison.Ordinal);
		Assert.Contains("about 7.5 MB", html, StringComparison.Ordinal);
		Assert.Contains($"data-demo-source=\"{HelloSource}\"", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AppLookupIgnoresCase()
	{
		var html = _converter.ToHtml("[demo app=\"Hello-Uno\"]");

		Assert.Contains("data-demo-src=\"https://cdn.mzikmund.dev/demos/standalone/hello-uno/index.html\"", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AppAttributesOverrideTheManifest()
	{
		var html = _converter.ToHtml("[demo app=\"hello-uno\" height=\"600\" title=\"Mine\" size=\"2\"]");

		Assert.Contains("--demo-height: 600px", html, StringComparison.Ordinal);
		Assert.Contains(">Mine<", html, StringComparison.Ordinal);
		Assert.Contains("about 2 MB", html, StringComparison.Ordinal);
	}

	[Fact]
	public void UnknownAppRendersNotice()
	{
		var html = _converter.ToHtml("[demo app=\"nope<b>\"]");

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.Contains("Demo unavailable", html, StringComparison.Ordinal);
		Assert.Contains("nope&lt;b&gt;", html, StringComparison.Ordinal);
		Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-src", html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("[demo app=\"theming\"]")]
	[InlineData("[demo name=\"hello-uno\"]")]
	public void HostDemosAndAppsDontMix(string markdown)
	{
		var html = _converter.ToHtml(markdown);

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-src", html, StringComparison.Ordinal);
	}

	[Theory]
	[InlineData("[demo app=\"hello-uno\" name=\"theming\"]")]
	[InlineData("[demo app=\"hello-uno\" src=\"https://apps.example.com/\"]")]
	[InlineData("[demo app=\" \"]")]
	public void AppNeedsToBeTheOnlyTarget(string markdown)
	{
		var html = _converter.ToHtml(markdown);

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.DoesNotContain("data-demo-src", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AppNameIsEscapedInTheUrl()
	{
		var html = _converter.ToHtml("[demo app=\"odd name\"]");

		Assert.Contains("data-demo-src=\"https://cdn.mzikmund.dev/demos/standalone/odd%20name/index.html\"", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AppTitleIsHtmlEncoded()
	{
		var html = _converter.ToHtml("[demo app=\"hello-uno\" title=\"<script>alert('x')</script>\"]");

		Assert.DoesNotContain("<script>", html, StringComparison.Ordinal);
		Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AppWithoutCatalogRendersNotice()
	{
		MarkdownConverter converter = new(Options, new FixedCatalogProvider(null));

		var html = converter.ToHtml("[demo app=\"hello-uno\"]");

		Assert.Contains("demo-embed--error", html, StringComparison.Ordinal);
		Assert.Contains("demos.json", html, StringComparison.Ordinal);
	}

	private sealed class FixedCatalogProvider(DemoCatalog? catalog) : IDemoCatalogProvider
	{
		public DemoCatalog? Current => catalog;
	}
}
