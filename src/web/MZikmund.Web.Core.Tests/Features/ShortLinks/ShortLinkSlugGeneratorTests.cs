using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Core.Features.ShortLinks;

namespace MZikmund.Web.Core.Tests.Features.ShortLinks;

public class ShortLinkSlugGeneratorTests
{
	[Theory]
	[InlineData(4)]
	[InlineData(6)]
	public void Generate_ReturnsAValidSlugOfTheRequestedLength(int length)
	{
		var slug = ShortLinkSlugGenerator.Generate(length);

		Assert.Equal(length, slug.Length);
		Assert.True(ShortLinkRules.IsValidSlug(slug));
	}

	[Fact]
	public void Generate_AvoidsLookAlikeCharacters()
	{
		var all = string.Concat(Enumerable.Range(0, 200).Select(_ => ShortLinkSlugGenerator.Generate(8)));

		Assert.DoesNotContain(all, c => "0o1li".Contains(c));
	}
}
