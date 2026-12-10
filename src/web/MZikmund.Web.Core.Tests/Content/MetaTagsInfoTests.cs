using Moq;
using MZikmund.Web.Configuration;
using MZikmund.Web.Configuration.ConfigSections;
using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Core.Tests.Content;

public class MetaTagsInfoTests
{
	[Theory]
	[InlineData("Blog", 1, "Blog")]
	[InlineData("Blog", 0, "Blog")]
	[InlineData("Blog", 2, "Blog – Page 2")]
	public void WithPageNumber(string title, int pageNumber, string expected) =>
		Assert.Equal(expected, MetaTagsInfo.WithPageNumber(title, pageNumber));

	[Fact]
	public void OgTypeDefaultsToWebsite()
	{
		Mock<ISiteConfiguration> siteConfiguration = new();
		siteConfiguration.Setup(c => c.General).Returns(new GeneralOptions());

		MetaTagsInfo metaTags = new(siteConfiguration.Object);

		Assert.Equal("website", metaTags.OgType);
	}
}
