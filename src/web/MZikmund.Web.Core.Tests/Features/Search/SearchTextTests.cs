using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Tests.Features.Search;

public class SearchTextTests
{
	[Theory]
	[InlineData("Hello", "hello")]
	[InlineData("WinUI", "winui")]
	[InlineData("Česky", "cesky")]
	[InlineData("Příliš žluťoučký kůň", "prilis zlutoucky kun")]
	[InlineData("café", "cafe")]
	[InlineData("", "")]
	public void Fold_LowerCasesAndStripsDiacritics(string input, string expected) =>
		Assert.Equal(expected, SearchText.Fold(input));

	[Fact]
	public void Tokenize_SplitsOnPunctuationAndWhitespace()
	{
		var terms = Terms("Hello, world! Uno-Platform (rocks).");

		Assert.Equal(["hello", "world", "uno", "platform", "rocks"], terms);
	}

	[Fact]
	public void Tokenize_ReportsWhereEachWordSitsInTheOriginal()
	{
		const string text = "  Žluťoučký kůň";

		var tokens = SearchText.Tokenize(text);

		Assert.Equal(2, tokens.Count);
		Assert.Equal("zlutoucky", tokens[0].Term);
		Assert.Equal("Žluťoučký", text.Substring(tokens[0].Start, tokens[0].Length));
		Assert.Equal("kůň", text.Substring(tokens[1].Start, tokens[1].Length));
	}

	[Theory]
	[InlineData("C# rocks", "c#", "rocks")]
	[InlineData("F# and C++", "f#", "and", "c++")]
	[InlineData("ASP.NET Core", "asp", "net", "core")]
	[InlineData(".NET 10", "net", "10")]
	[InlineData("#uno", "uno")]
	public void Tokenize_KeepsLanguageNamesWhole(string text, params string[] expected) =>
		Assert.Equal(expected, Terms(text));

	[Theory]
	[InlineData("don't")]
	[InlineData("don’t")]
	public void Tokenize_DropsApostropheInsideWord(string text)
	{
		var token = Assert.Single(SearchText.Tokenize(text));

		Assert.Equal("dont", token.Term);
		Assert.Equal(text.Length, token.Length);
	}

	[Fact]
	public void Tokenize_TreatsQuotesAroundWordsAsSeparators() =>
		Assert.Equal(["quoted", "words"], Terms("'quoted' 'words'"));

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  \t\n ")]
	[InlineData("?!...")]
	public void Tokenize_ReturnsNothingForTextWithoutWords(string? text) =>
		Assert.Empty(SearchText.Tokenize(text));

	[Fact]
	public void Tokenize_SkipsAbsurdlyLongRuns() =>
		Assert.Equal(["short"], Terms($"short {new string('x', 60)}"));

	[Theory]
	[InlineData("navigation", "navigation", true)]
	[InlineData("navigtion", "navigation", true)] // deletion
	[InlineData("navigattion", "navigation", true)] // insertion
	[InlineData("navigasion", "navigation", true)] // substitution
	[InlineData("navigaiton", "navigation", true)] // adjacent swap
	[InlineData("navigatio", "navigation", true)]
	[InlineData("avigation", "navigation", true)]
	[InlineData("nvigtion", "navigation", false)]
	[InlineData("navigation", "navigator", false)]
	[InlineData("abcde", "abdce", true)]
	[InlineData("abcde", "badce", false)]
	[InlineData("", "a", true)]
	[InlineData("", "ab", false)]
	public void IsWithinOneEdit_AllowsASingleTypo(string a, string b, bool expected)
	{
		Assert.Equal(expected, SearchText.IsWithinOneEdit(a, b));
		Assert.Equal(expected, SearchText.IsWithinOneEdit(b, a));
	}

	[Theory]
	[InlineData("the", true)]
	[InlineData("how", true)]
	[InlineData("uno", false)]
	public void IsStopWord_KnowsCommonEnglishWords(string term, bool expected) =>
		Assert.Equal(expected, SearchText.IsStopWord(term));

	private static string[] Terms(string text) => SearchText.Tokenize(text).Select(token => token.Term).ToArray();
}
