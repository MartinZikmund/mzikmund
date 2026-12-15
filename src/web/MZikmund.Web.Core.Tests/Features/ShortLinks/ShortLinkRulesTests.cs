using MZikmund.DataContracts.ShortLinks;

namespace MZikmund.Web.Core.Tests.Features.ShortLinks;

public class ShortLinkRulesTests
{
	[Theory]
	[InlineData("ndc", true)]
	[InlineData("ndc-2026", true)]
	[InlineData("a", true)]
	[InlineData("uno_7", true)]
	[InlineData("", false)]
	[InlineData("NDC", false)]
	[InlineData("-ndc", false)]
	[InlineData("ndc-", false)]
	[InlineData("ndc/oslo", false)]
	[InlineData("ndc oslo", false)]
	[InlineData("ndc.oslo", false)]
	public void IsValidSlug(string slug, bool expected) =>
		Assert.Equal(expected, ShortLinkRules.IsValidSlug(slug));

	[Fact]
	public void IsValidSlug_TooLong_IsRejected() =>
		Assert.False(ShortLinkRules.IsValidSlug(new string('a', ShortLinkRules.MaxSlugLength + 1)));

	[Theory]
	[InlineData(" NDC ", "ndc")]
	[InlineData("/Talk/", "talk")]
	[InlineData(null, "")]
	public void NormalizeSlug(string? slug, string expected) =>
		Assert.Equal(expected, ShortLinkRules.NormalizeSlug(slug));

	[Theory]
	[InlineData("https://github.com/unoplatform/uno", true)]
	[InlineData("http://example.com", true)]
	[InlineData("/speaking", true)]
	[InlineData("/blog/post?x=1#top", true)]
	[InlineData("//evil.example", false)]
	[InlineData("javascript:alert(1)", false)]
	[InlineData("ftp://example.com", false)]
	[InlineData("speaking", false)]
	[InlineData("", false)]
	[InlineData(null, false)]
	public void IsValidTargetUrl(string? url, bool expected) =>
		Assert.Equal(expected, ShortLinkRules.IsValidTargetUrl(url));
}
