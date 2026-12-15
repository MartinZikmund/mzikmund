using MZikmund.Web.Core.Features.ErrorPages;

namespace MZikmund.Web.Core.Tests.Features.ErrorPages;

public class ErrorSearchWordsTests
{
	[Theory]
	[InlineData("/blog/uno-platform-hot-reload", "uno platform hot reload")]
	[InlineData("/2019/05/Uno_Platform.html", "uno platform")]
	[InlineData("/blog/hello%20world", "hello world")]
	[InlineData("/blog/Příliš-žluťoučký", "příliš žluťoučký")]
	[InlineData("/blog/the-art-of-the-deal", "art deal")]
	[InlineData("/blog/post/2021/06/winui", "winui")]
	[InlineData("/old/page.aspx?id=42&ref=mail", "old page")]
	public void FromPath_TurnsAUrlIntoSearchWords(string path, string expected) =>
		Assert.Equal(expected, ErrorSearchWords.FromPath(path));

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("/")]
	[InlineData("/2019/05/12")]
	[InlineData("/blog/post/index.html")]
	public void FromPath_ReturnsEmptyWhenThereIsNothingToSearchFor(string? path) =>
		Assert.Equal(string.Empty, ErrorSearchWords.FromPath(path));

	[Fact]
	public void FromPath_KeepsEachWordOnceAndCapsTheCount()
	{
		var result = ErrorSearchWords.FromPath("/alpha-beta-alpha-gamma-delta-epsilon-zeta-eta-theta");

		Assert.Equal("alpha beta gamma delta epsilon zeta", result);
	}

	[Fact]
	public void FromPath_SurvivesBrokenEscapes() =>
		Assert.StartsWith("broken", ErrorSearchWords.FromPath("/broken%zz"));

	[Fact]
	public void FromPath_NeverExceedsTheQueryLimit()
	{
		var result = ErrorSearchWords.FromPath("/" + new string('a', 5000));

		Assert.True(result.Length <= ErrorSearchWords.MaxLength);
	}
}
