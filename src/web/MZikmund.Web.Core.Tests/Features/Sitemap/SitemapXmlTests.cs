using System.Xml.Linq;
using MZikmund.Web.Core.Features.Sitemap;

namespace MZikmund.Web.Core.Tests.Features.Sitemap;

public class SitemapXmlTests
{
	[Fact]
	public void Build_WritesLocAndUtcLastmodAndEscapesXml()
	{
		var xml = SitemapXml.Build(
			"https://example.com/",
			[
				new SitemapEntry("/blog/a&b", new DateTimeOffset(2026, 12, 9, 14, 30, 0, TimeSpan.FromHours(2))),
				new SitemapEntry("/contact"),
			]);

		XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
		var urls = XDocument.Parse(xml).Root!.Elements(ns + "url").ToArray();
		Assert.Equal("https://example.com/blog/a&b", urls[0].Element(ns + "loc")!.Value);
		Assert.Equal("2026-12-09T12:30:00Z", urls[0].Element(ns + "lastmod")!.Value);
		Assert.Null(urls[1].Element(ns + "lastmod"));
		Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", xml);
	}
}
