using System.Text.RegularExpressions;
using MZikmund.Web.Core.Services.Ads;

namespace MZikmund.Web.Core.Tests.Services.Ads;

public partial class InArticleAdPlacerTests
{
	private const string Slot = "<aside class=\"ad\"></aside>";

	private static readonly InArticleAdRules Rules = new();

	private static string P(int words = 100) => $"<p>{string.Join(' ', Enumerable.Repeat("word", words))}.</p>\n";

	private static string H2(string id) => $"<h2 id=\"{id}\">Section {id}</h2>\n";

	private static string Repeat(string html, int count) => string.Concat(Enumerable.Repeat(html, count));

	// Four 100-word paragraphs per section.
	private static string Sections(int count) =>
		string.Concat(Enumerable.Range(1, count).Select(index => H2($"s{index}") + Repeat(P(), 4)));

	private static InArticleAdPlacement Place(string html, InArticleAdRules? rules = null) =>
		InArticleAdPlacer.Place(html, Slot, rules ?? Rules);

	private static int Count(string text, string value) => text.Split(value).Length - 1;

	private static IEnumerable<int> IndexesOf(string text, string value)
	{
		for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + 1, StringComparison.Ordinal))
		{
			yield return index;
		}
	}

	[GeneratedRegex("<h2 id=\"[^\"]+\">")]
	private static partial Regex HeadingRegex();

	private static void AssertOnlySlotsWereAdded(string original, InArticleAdPlacement result)
	{
		Assert.Equal(original, result.Html.Replace(Slot + "\n", ""));
		Assert.Equal(result.Count, Count(result.Html, Slot));
	}

	// --- Thresholds ----------------------------------------------------------

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  \n")]
	public void EmptyContent_GetsNoAds(string? html)
	{
		var result = InArticleAdPlacer.Place(html, Slot, Rules);

		Assert.Equal(html ?? "", result.Html);
		Assert.Equal(0, result.Count);
	}

	[Fact]
	public void ShortPost_GetsNoAds()
	{
		var html = Repeat(P(), 5);

		var result = Place(html);

		Assert.Equal(0, result.Count);
		Assert.Equal(html, result.Html);
	}

	[Theory]
	[InlineData(5, 0)]
	[InlineData(6, 1)]
	[InlineData(15, 1)]
	[InlineData(16, 2)]
	[InlineData(24, 3)]
	[InlineData(80, 3)]
	public void AdCountFollowsLength_UpToTheCap(int hundredsOfWords, int expected)
	{
		var html = Repeat(P(), hundredsOfWords);

		var result = Place(html);

		Assert.Equal(expected, result.Count);
		AssertOnlySlotsWereAdded(html, result);
	}

	[Fact]
	public void MaxAds_IsAHardCap()
	{
		var result = Place(Repeat(P(), 80), Rules with { MaxAds = 1 });

		Assert.Equal(1, result.Count);
	}

	[Fact]
	public void MaxAdsZero_TurnsPlacementOff()
	{
		var result = Place(Repeat(P(), 80), Rules with { MaxAds = 0 });

		Assert.Equal(0, result.Count);
	}

	[Fact]
	public void CodeDoesNotCountAsWords()
	{
		var code = $"<div class=\"csharp\"><pre>{string.Join(' ', Enumerable.Repeat("code", 2000))}</pre></div>\n";
		var html = Repeat(P(), 3) + code + Repeat(P(), 2);

		Assert.Equal(0, Place(html).Count);
	}

	// --- Position ------------------------------------------------------------

	[Fact]
	public void PrefersTheSectionBoundaryNearestTheMiddle()
	{
		var html = Repeat(P(), 3) + H2("a") + Repeat(P(), 2) + H2("b") + Repeat(P(), 5);

		var result = Place(html);

		Assert.Equal(1, result.Count);
		Assert.Contains($"</p>\n{Slot}\n<h2 id=\"b\">", result.Html);
	}

	[Fact]
	public void FallsBackToBetweenParagraphs_WhenThereAreNoHeadings()
	{
		var html = Repeat(P(), 10);

		var result = Place(html);

		Assert.Equal(1, result.Count);
		Assert.Equal(Repeat(P(), 5) + Slot + "\n" + Repeat(P(), 5), result.Html);
	}

	[Fact]
	public void NeverWithinTheLeadIn()
	{
		// The only section boundary sits after two paragraphs.
		var html = Repeat(P(200), 2) + H2("a") + "<ul><li>" + Repeat(P(), 8) + "</li></ul>\n";

		Assert.Equal(0, Place(html).Count);
	}

	[Fact]
	public void LeadInCountsWords_NotJustParagraphs()
	{
		var html = Repeat(P(10), 3) + H2("a") + Repeat(P(), 7);

		var result = Place(html);

		Assert.DoesNotContain($"{Slot}\n<h2 id=\"a\">", result.Html);
		Assert.Equal(1, result.Count);
	}

	[Fact]
	public void KeepsItsDistanceFromTheEndOfTheArticle()
	{
		// The best boundary is 200 words from the end, where the end-of-article ad follows.
		var html = "<ul><li>" + Repeat(P(), 6) + "</li></ul>\n" + Repeat(P(), 3) + H2("late") + Repeat(P(), 2);

		Assert.Equal(0, Place(html).Count);
	}

	[Fact]
	public void KeepsAdsApart()
	{
		var html = Sections(8);

		var result = Place(html);

		Assert.Equal(3, result.Count);
		var between = result.Html.Split(Slot)[1..^1];
		Assert.All(between, part => Assert.True(Count(part, "word") >= Rules.MinWordsBetweenAds));
		AssertOnlySlotsWereAdded(html, result);
	}

	[Fact]
	public void SpacingBelowTheDensityFloor_IsClamped()
	{
		InArticleAdRules loose = new() { MinWordsBetweenAds = 1, WordsPerAd = 1, MaxAds = 50, MinWords = 0, MinWordsAfterLastAd = 0 };

		var result = Place(Repeat(P(), 12), loose);

		// 1200 words, lead-in aside: no more than one ad per 300 words.
		Assert.InRange(result.Count, 1, 3);
		var between = result.Html.Split(Slot)[1..^1];
		Assert.All(between, part => Assert.True(Count(part, "word") >= InArticleAdRules.SpacingFloor));
	}

	// --- Forbidden neighbours ------------------------------------------------

	public static TheoryData<string> UnsafeBlocks => new()
	{
		"<pre><code>var x = 1;</code></pre>",
		"<div class=\"csharp\"><pre>var x = 1;</pre></div>",
		"<script src=\"https://gist.github.com/MartinZikmund/abc.js\"></script>",
		"<table><tr><td>cell cell cell cell cell cell cell cell cell</td></tr></table>",
		"<ul><li>item item item item item item item item item</li></ul>",
		"<ol><li>item item item item item item item item item</li></ol>",
		"<figure><img src=\"a.png\" alt=\"\"><figcaption>caption caption caption caption caption caption caption caption</figcaption></figure>",
		"<p><img src=\"a.png\" alt=\"word word word word word word word word word\"></p>",
		"<p><a href=\"a.png\"><img src=\"a.png\"></a> word word word word word word word word word</p>",
		"<blockquote><p>quote quote quote quote quote quote quote quote quote</p></blockquote>",
		"<iframe src=\"https://www.youtube.com/embed/x\"></iframe>",
		"<div class=\"demo-embed\" data-demo><button type=\"button\">Run interactive demo</button></div>",
		"<h2 id=\"x\">Heading</h2>",
		"<hr />",
		"<p><a href=\"/download\">Download</a></p>",
		"<details><summary>More</summary><p>word word word word word word word word word</p></details>",
		"Loose text outside of any paragraph, long enough to look like one.",
	};

	[Theory]
	[MemberData(nameof(UnsafeBlocks))]
	public void NeverDirectlyAfter(string unsafeBlock)
	{
		if (unsafeBlock.StartsWith("<h2", StringComparison.Ordinal))
		{
			// P + heading leaves the gap before the heading open; see NeverRightAfterAHeading.
			return;
		}

		// Every gap follows the unsafe block.
		var html = Repeat(P() + unsafeBlock + "\n", 12);

		Assert.Equal(0, Place(html).Count);
	}

	[Theory]
	[MemberData(nameof(UnsafeBlocks))]
	public void NeverDirectlyBefore(string unsafeBlock)
	{
		if (unsafeBlock.StartsWith("<h2", StringComparison.Ordinal))
		{
			// Before a heading is the preferred spot.
			return;
		}

		var html = Repeat(unsafeBlock + "\n" + P(), 12);

		Assert.Equal(0, Place(html).Count);
	}

	[Fact]
	public void NeverRightAfterAHeading()
	{
		var html = Repeat("<ul><li>item</li></ul>" + H2("a") + P(), 12);

		Assert.Equal(0, Place(html).Count);
	}

	[Fact]
	public void NeverAfterAParagraphThatIntroducesWhatFollows()
	{
		var leadIn = $"<p>{string.Join(' ', Enumerable.Repeat("word", 100))}:</p>\n";

		Assert.Equal(0, Place(Repeat(leadIn, 12)).Count);
	}

	[Fact]
	public void AOneLinerIsNoBufferAgainstTheBlockAboveIt()
	{
		var html = Repeat(P(), 5) + "<pre><code>var x = 1;</code></pre>" + P(10) + H2("a") + Repeat(P(), 5);

		var result = Place(html);

		Assert.Equal(1, result.Count);
		Assert.DoesNotContain(Slot + "\n<h2", result.Html);
	}

	[Fact]
	public void LooseTextCountsTowardsLength()
	{
		var loose = string.Join(' ', Enumerable.Repeat("word", 150));
		var paragraphs = Repeat(P(90), 6);

		Assert.Equal(0, Place(paragraphs).Count);
		Assert.Equal(1, Place(loose + paragraphs).Count);
	}

	[Fact]
	public void SkipsUnsafeBoundary_ForASafeOneNearby()
	{
		var code = "<pre><code>var x = 1;</code></pre>\n";
		var html = Repeat(P(), 4) + code + H2("unsafe") + Repeat(P(), 2) + H2("safe") + Repeat(P(), 4);

		var result = Place(html);

		Assert.Equal(1, result.Count);
		Assert.Contains($"{Slot}\n<h2 id=\"safe\">", result.Html);
	}

	[Fact]
	public void IgnoresMarkupNestedInsideBlocks()
	{
		// Paragraphs inside a list or quote are not top-level gaps.
		var html = Repeat(P(), 3) + "<blockquote>" + Repeat(P(), 10) + "</blockquote>\n";

		Assert.Equal(0, Place(html).Count);
	}

	// --- Opt-out and manual markers ------------------------------------------

	[Theory]
	[InlineData("<!-- no-ads -->")]
	[InlineData("<!--no-ads-->")]
	[InlineData("<!-- NO-ADS -->")]
	public void OptOutMarker_DisablesAds(string marker)
	{
		var html = marker + "\n" + Repeat(P(), 10) + "<!-- ad -->\n" + Repeat(P(), 10);

		var result = Place(html);

		Assert.Equal(0, result.Count);
		Assert.Equal(html, result.Html);
	}

	[Fact]
	public void ManualMarker_PlacesASlotThere_EvenInAShortPost()
	{
		var html = Repeat(P(), 3) + "<!-- ad -->\n" + Repeat(P(), 3);

		var result = Place(html);

		Assert.Equal(1, result.Count);
		Assert.Equal(Repeat(P(), 3) + Slot + "\n\n" + Repeat(P(), 3), result.Html);
	}

	[Fact]
	public void ManualMarkers_ReplaceAutomaticPlacement()
	{
		var html = Repeat(P(), 3) + "<!-- ad -->\n" + Repeat(P(), 3) + H2("a") + Repeat(P(), 20);

		var result = Place(html);

		Assert.Equal(1, result.Count);
		Assert.DoesNotContain($"{Slot}\n<h2", result.Html);
	}

	[Theory]
	[InlineData("<pre><code>var x = 1;</code></pre>\n", "")]
	[InlineData("", "<pre><code>var x = 1;</code></pre>\n")]
	[InlineData("<h2 id=\"x\">Heading</h2>\n", "")]
	[InlineData("", "<ul><li>item</li></ul>\n")]
	public void ManualMarker_NextToUnsafeContent_IsIgnored(string before, string after)
	{
		var html = Repeat(P(), 5) + before + "<!-- ad -->\n" + after + Repeat(P(), 5);

		var result = Place(html);

		Assert.Equal(0, result.Count);
		Assert.Equal(html, result.Html);
	}

	[Fact]
	public void ManualMarker_AboveTheFold_IsIgnored()
	{
		var html = P() + "<!-- ad -->\n" + Repeat(P(), 9);

		Assert.Equal(0, Place(html).Count);
	}

	[Fact]
	public void ManualMarkers_StillObeySpacingAndTheCap()
	{
		var tooClose = Repeat(P(), 3) + "<!-- ad -->\n" + Repeat(P(), 2) + "<!-- ad -->\n" + Repeat(P(), 5);
		var many = Repeat(Repeat(P(), 6) + "<!-- ad -->\n", 6) + Repeat(P(), 6);

		Assert.Equal(1, Place(tooClose).Count);
		Assert.Equal(3, Place(many).Count);
	}

	[Fact]
	public void MarkerInsideAParagraphOrCode_IsNotAMarker()
	{
		var html = Repeat(P(), 2) + "<p>word <!-- ad --> word</p>\n<pre><code>&lt;!-- ad --&gt;</code></pre>\n" + P();

		var result = Place(html);

		Assert.Equal(0, result.Count);
		Assert.Equal(html, result.Html);
	}

	// --- Well-formedness -----------------------------------------------------

	[Theory]
	[InlineData("<div><p>unclosed</p>")]
	[InlineData("</div>")]
	[InlineData("<p>crossed <b>tags</p></b>")]
	[InlineData("<!-- never closed")]
	[InlineData("<p title=\"unterminated>text</p>")]
	public void HtmlItCannotBalance_IsLeftAlone(string broken)
	{
		var html = Repeat(P(), 6) + broken + "\n" + Repeat(P(), 6);

		var result = Place(html);

		Assert.Equal(0, result.Count);
		Assert.Equal(html, result.Html);
	}

	[Fact]
	public void TagLikeTextInScriptsAndAttributes_DoesNotConfuseIt()
	{
		var tricky =
			"<script>if (a < b) { document.write('</p><div>'); }</script>\n" +
			"<p title=\"a > b </p>\">word word word word word word word word word word</p>\n" +
			"<p>line<br>break and <img src=\"x.png\"> void tags</p>\n";
		var html = tricky + Sections(3);

		var result = Place(html);

		Assert.Equal(1, result.Count);
		AssertOnlySlotsWereAdded(html, result);
	}

	[Fact]
	public void SlotsLandOnlyBetweenTopLevelBlocks_AndHeadingsAreUntouched()
	{
		var html = Sections(3) + "<ul><li>" + P() + "</li></ul>\n<blockquote>" + P() + "</blockquote>\n" + Sections(5);

		var result = Place(html);

		Assert.Equal(3, result.Count);
		AssertOnlySlotsWereAdded(html, result);
		Assert.All(
			IndexesOf(result.Html, Slot),
			index =>
			{
				Assert.EndsWith("</p>\n", result.Html[..index]);
				Assert.StartsWith("\n<h2 id=", result.Html[(index + Slot.Length)..]);
			});
		Assert.Equal(
			HeadingRegex().Matches(html).Select(match => match.Value),
			HeadingRegex().Matches(result.Html).Select(match => match.Value));
	}
}
