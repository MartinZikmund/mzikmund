using System.Globalization;
using System.Xml.Linq;

namespace MZikmund.Web.Core.Features.Sitemap;

public static class SitemapXml
{
	private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";

	public static string Build(string baseUrl, IEnumerable<SitemapEntry> entries)
	{
		baseUrl = baseUrl.TrimEnd('/');

		XElement root = new(Ns + "urlset");
		foreach (var entry in entries)
		{
			XElement url = new(Ns + "url", new XElement(Ns + "loc", baseUrl + entry.Path));
			if (entry.LastModified is { } lastModified)
			{
				url.Add(new XElement(Ns + "lastmod", lastModified.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture)));
			}

			root.Add(url);
		}

		XDocument document = new(new XDeclaration("1.0", "utf-8", null), root);
		return document.Declaration + Environment.NewLine + document.Root;
	}
}
