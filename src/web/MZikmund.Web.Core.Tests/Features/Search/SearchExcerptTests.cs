using MZikmund.DataContracts.Search;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Tests.Features.Search;

public class SearchExcerptTests
{
	[Fact]
	public void Highlight_MarksMatchingWordsAndKeepsOriginalCasing()
	{
		var segments = SearchExcerpt.Highlight("Uno Platform Navigation", Terms("nav", "uno"));

		Assert.Equal(
			[new("Uno", true), new(" Platform ", false), new("Navigation", true)],
			segments);
	}

	[Fact]
	public void Highlight_MatchesThroughDiacritics()
	{
		var segments = SearchExcerpt.Highlight("Píšeme česky", Terms("cesky"));

		Assert.Equal([new("Píšeme ", false), new("česky", true)], segments);
	}

	[Fact]
	public void Highlight_MarksTyposOnlyForFuzzyTerms()
	{
		const string text = "Simple navigation";

		Assert.Equal([new(text, false)], SearchExcerpt.Highlight(text, [new("navigtion")]));
		Assert.Equal(
			[new("Simple ", false), new("navigation", true)],
			SearchExcerpt.Highlight(text, [new("navigtion", IsFuzzy: true)]));
	}

	[Fact]
	public void Highlight_WithoutTermsReturnsTheTextUnmarked() =>
		Assert.Equal([new("Plain text", false)], SearchExcerpt.Highlight("Plain text", []));

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public void Highlight_ReturnsNothingForNoText(string? text) =>
		Assert.Empty(SearchExcerpt.Highlight(text, Terms("uno")));

	[Fact]
	public void Highlight_NeverProducesMarkup()
	{
		const string text = "<script>alert('uno')</script> & <b>uno</b>";

		var segments = SearchExcerpt.Highlight(text, Terms("uno", "script"));

		// The text comes back verbatim, only cut into runs: escaping stays the renderer's job.
		Assert.Equal(text, string.Concat(segments.Select(segment => segment.Text)));
		Assert.All(segments.Where(segment => segment.IsMatch), segment => Assert.DoesNotContain('<', segment.Text));
	}

	[Fact]
	public void Around_ReturnsShortTextWhole()
	{
		var segments = SearchExcerpt.Around("A short abstract about Uno.", 0, Terms("uno"));

		Assert.Equal([new("A short abstract about ", false), new("Uno", true), new(".", false)], segments);
	}

	[Fact]
	public void Around_CutsAWindowAroundTheMatchAtWordBoundaries()
	{
		var text = $"{Words("before", 60)} needle {Words("after", 60)}";
		var offset = text.IndexOf("needle", StringComparison.Ordinal);

		var segments = SearchExcerpt.Around(text, offset, Terms("needle"), maxLength: 100);
		var excerpt = string.Concat(segments.Select(segment => segment.Text));

		Assert.StartsWith("…before", excerpt);
		Assert.EndsWith("after…", excerpt);
		Assert.Contains(new SearchTextSegment("needle", true), segments);
		Assert.InRange(excerpt.Length, 60, 102);
	}

	[Fact]
	public void Around_StartsAtTheBeginningWhenTheMatchIsEarly()
	{
		var text = $"needle {Words("after", 60)}";

		var segments = SearchExcerpt.Around(text, 0, Terms("needle"), maxLength: 100);

		Assert.Equal(new("needle", true), segments[0]);
		Assert.EndsWith("…", segments[^1].Text);
	}

	[Fact]
	public void Around_EndsAtTheEndWhenTheMatchIsLate()
	{
		var text = $"{Words("before", 60)} needle";

		var segments = SearchExcerpt.Around(text, text.Length - 6, Terms("needle"), maxLength: 100);

		Assert.StartsWith("…", segments[0].Text);
		Assert.Equal(new("needle", true), segments[^1]);
	}

	[Fact]
	public void Around_TruncatesAnUnmatchedAbstract()
	{
		var segments = SearchExcerpt.Around(Words("word", 100), 0, Terms("missing"), maxLength: 50);

		var segment = Assert.Single(segments);
		Assert.False(segment.IsMatch);
		Assert.EndsWith("word…", segment.Text);
		Assert.InRange(segment.Text.Length, 25, 51);
	}

	private static SearchQueryTerm[] Terms(params string[] terms) => terms.Select(term => new SearchQueryTerm(term)).ToArray();

	private static string Words(string word, int count) => string.Join(' ', Enumerable.Repeat(word, count));
}
