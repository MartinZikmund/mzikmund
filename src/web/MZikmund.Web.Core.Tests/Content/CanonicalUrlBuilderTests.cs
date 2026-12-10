using Microsoft.AspNetCore.Http;
using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Core.Tests.Content;

public class CanonicalUrlBuilderTests
{
	private static readonly Uri SiteUrl = new("https://mzikmund.dev");

	[Theory]
	[InlineData("", "", "https://mzikmund.dev/")]
	[InlineData("/", "", "https://mzikmund.dev/")]
	[InlineData("/Blog", "", "https://mzikmund.dev/blog")]
	[InlineData("/Blog/", "", "https://mzikmund.dev/blog")]
	[InlineData("/Blog/WinUI-3-On-Xbox/", "", "https://mzikmund.dev/blog/winui-3-on-xbox")]
	[InlineData("/blog/winui-3-on-xbox", "?comment=7c9e6679-7425-40de-944b-e07fc1f90ae7&sort=top", "https://mzikmund.dev/blog/winui-3-on-xbox")]
	[InlineData("/blog", "?pageNumber=2", "https://mzikmund.dev/blog?pageNumber=2")]
	[InlineData("/blog", "?PAGENUMBER=3&sortBy=x", "https://mzikmund.dev/blog?pageNumber=3")]
	[InlineData("/blog", "?pageNumber=1", "https://mzikmund.dev/blog")]
	[InlineData("/blog", "?pageNumber=abc", "https://mzikmund.dev/blog")]
	[InlineData("/blog", "?pageNumber=-2", "https://mzikmund.dev/blog")]
	[InlineData("/blog/tags/c%23", "", "https://mzikmund.dev/blog/tags/c%23")]
	public void Build(string path, string query, string expected)
	{
		var queryCollection = new QueryCollection(Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(query));

		var canonical = CanonicalUrlBuilder.Build(SiteUrl, new PathString(path), queryCollection);

		Assert.Equal(expected, canonical);
	}

	[Fact]
	public void Build_IgnoresSiteUrlPath()
	{
		var canonical = CanonicalUrlBuilder.Build(new Uri("https://mzikmund.dev/"), new PathString("/Videos"), null);

		Assert.Equal("https://mzikmund.dev/videos", canonical);
	}
}
