using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Core.Features.LlmsTxt;

public static partial class LlmsTxtBuilder
{
	public const int MaxAbstractLength = 200;

	public static string Build(string baseUrl, LlmsTxtData data)
	{
		baseUrl = baseUrl.TrimEnd('/');
		StringBuilder sb = new();

		sb.Append("# Martin Zikmund\n\n");
		sb.Append("> Personal website of Martin Zikmund, a freelance .NET engineer, Microsoft MVP and Uno Platform maintainer based in Prague. ");
		sb.Append("It hosts a blog about .NET, C# and cross-platform UI, conference talks and videos, and the apps he builds.\n\n");

		AppendSection(sb, "Pages",
		[
			Link("About", baseUrl + "/about", "Who Martin is and what he works on"),
			Link("Blog", baseUrl + "/blog", "Articles about .NET, C#, Uno Platform and app development"),
			Link("Apps", baseUrl + "/apps", "Apps for Windows, Android, iOS and the web"),
			Link("Speaking", baseUrl + "/speaking", "Conference talks on Uno Platform and .NET, with recordings and speaker bios"),
			Link("Open source", baseUrl + "/open-source", "Open-source projects and contributions"),
			Link("Videos", baseUrl + "/videos", "Latest videos from his YouTube channel"),
			Link("Contact", baseUrl + "/contact", "Email and social profiles"),
			Link("Colophon", baseUrl + "/colophon", "How this site is built"),
		]);

		AppendSection(sb, "Feeds",
		[
			Link("RSS", baseUrl + "/rss", "All blog posts as RSS"),
			Link("Atom", baseUrl + "/atom", "All blog posts as Atom"),
		]);

		if (data.Categories.Count > 0)
		{
			AppendSection(sb, "Blog categories", data.Categories.Select(c =>
				Link(c.DisplayName, CanonicalUrl(baseUrl, $"/blog/categories/{c.RouteName}"), $"{c.PostCount.ToString(CultureInfo.InvariantCulture)} {(c.PostCount == 1 ? "post" : "posts")}")));
		}

		if (data.Posts.Count > 0)
		{
			AppendSection(sb, "Latest posts", data.Posts.Select(p =>
				Link(p.Title, CanonicalUrl(baseUrl, $"/blog/{p.RouteName}"), p.Abstract)));
		}

		return sb.ToString();
	}

	private static string CanonicalUrl(string baseUrl, string path) =>
		CanonicalUrlBuilder.Build(new(baseUrl), new PathString(path), null);

	private static void AppendSection(StringBuilder sb, string heading, IEnumerable<string> lines)
	{
		sb.Append("## ").Append(heading).Append("\n\n");
		foreach (var line in lines)
		{
			sb.Append(line).Append('\n');
		}

		sb.Append('\n');
	}

	private static string Link(string title, string url, string? description)
	{
		var line = $"- [{EscapeTitle(title)}]({EscapeUrl(url)})";
		var text = Truncate(CollapseWhitespace(description));
		return text.Length == 0 ? line : $"{line}: {text}";
	}

	// Titles live inside [...], so brackets and backslashes must not leak out of the link text.
	private static string EscapeTitle(string title) =>
		CollapseWhitespace(title).Replace("\\", "\\\\").Replace("[", "\\[").Replace("]", "\\]");

	private static string EscapeUrl(string url) => url.Replace(" ", "%20").Replace("(", "%28").Replace(")", "%29");

	// Stored titles and abstracts may carry HTML entities or tags; plain text is what agents want.
	private static string CollapseWhitespace(string? text) =>
		string.IsNullOrWhiteSpace(text) ? "" : WhitespaceRegex().Replace(WebUtility.HtmlDecode(TagRegex().Replace(text, "")), " ").Trim();

	private static string Truncate(string text) =>
		text.Length <= MaxAbstractLength ? text : text[..(MaxAbstractLength - 1)].TrimEnd() + "…";

	[GeneratedRegex("<[^>]+>")]
	private static partial Regex TagRegex();

	[GeneratedRegex(@"\s+")]
	private static partial Regex WhitespaceRegex();
}
