using System.Net;
using System.Text.RegularExpressions;

namespace MZikmund.Web.Core.Services;

public partial class PostContentProcessor : IPostContentProcessor
{
	private readonly IMarkdownConverter _markdownConverter;

	private readonly IImageDimensionProvider? _dimensionProvider;

	public PostContentProcessor(
		IMarkdownConverter markdownConverter,
		IImageDimensionProvider? dimensionProvider = null)
	{
		_markdownConverter = markdownConverter;
		_dimensionProvider = dimensionProvider;
	}

	public async Task<string> ProcessAsync(string postContent)
	{
		var content = ReplaceGistUrlsWithEmbedScripts(postContent);
		content = _markdownConverter.ToHtml(content);
		content = AddLazyLoadingToImages(content);

		if (_dimensionProvider is not null)
		{
			var sources = ImageSources(content);
			if (sources.Count > 0)
			{
				var dimensions = await _dimensionProvider.GetAsync(sources);
				content = AddDimensionsToImages(content, dimensions);
			}
		}

		return content;
	}

	public Task<string> ProcessPreviewAsync(string postContent)
	{
		var content = ReplaceGistUrlsWithPreviewFrames(postContent);
		content = _markdownConverter.ToHtmlWithSourceLines(content);
		return Task.FromResult(content);
	}

	public static string ReplaceGistUrlsWithEmbedScripts(string content)
	{
		// Use Regex to replace each matched URL with its embed script
		return GistUrlRegex().Replace(content, match =>
		{
			return $"\n<script src=\"{match.Value}.js\"></script>\n";
		});
	}

	// Gist embeds use document.write, which would wipe a live-updated page, so the preview isolates each in
	// a frame. No line breaks are added, so source lines below a gist stay accurate.
	public static string ReplaceGistUrlsWithPreviewFrames(string content) =>
		GistUrlRegex().Replace(content, match =>
			$"<iframe class=\"gist-preview\" title=\"Gist\" srcdoc=\"&lt;script src=&quot;{match.Value}.js&quot;&gt;&lt;/script&gt;\"></iframe>");

	// The first image may sit above the fold, so it stays eager. Attributes already on a tag win.
	public static string AddLazyLoadingToImages(string html)
	{
		var isFirst = true;
		return ImgTagRegex().Replace(html, match =>
		{
			if (isFirst)
			{
				isFirst = false;
				return match.Value;
			}

			var tag = match.Value;
			var extra = "";
			if (!HasAttribute(tag, "loading"))
			{
				extra += " loading=\"lazy\"";
			}

			if (!HasAttribute(tag, "decoding"))
			{
				extra += " decoding=\"async\"";
			}

			return extra.Length == 0 ? tag : string.Concat(tag.AsSpan(0, 4), extra, tag.AsSpan(4));
		});
	}

	// Tags that already carry a width or height are left alone.
	public static string AddDimensionsToImages(string html, IReadOnlyDictionary<string, ImageDimensions> dimensions)
	{
		if (dimensions.Count == 0)
		{
			return html;
		}

		return ImgTagRegex().Replace(html, match =>
		{
			var tag = match.Value;
			if (HasAttribute(tag, "width") || HasAttribute(tag, "height") || GetSource(tag) is not { } src ||
				!dimensions.TryGetValue(src, out var size))
			{
				return tag;
			}

			return string.Concat(tag.AsSpan(0, 4), $" width=\"{size.Width}\" height=\"{size.Height}\"", tag.AsSpan(4));
		});
	}

	private static List<string> ImageSources(string html) =>
		ImgTagRegex().Matches(html)
			.Select(m => GetSource(m.Value))
			.OfType<string>()
			.Distinct()
			.ToList();

	private static string? GetSource(string tag)
	{
		var match = SrcAttributeRegex().Match(tag);
		return match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;
	}

	private static bool HasAttribute(string tag, string name) =>
		Regex.IsMatch(tag, $@"\s{name}(\s*=|[\s/>])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

	[GeneratedRegex(@"<img(?=[\s/>])[^>]*>", RegexOptions.IgnoreCase)]
	private static partial Regex ImgTagRegex();

	[GeneratedRegex(@"\ssrc\s*=\s*""([^""]*)""", RegexOptions.IgnoreCase)]
	private static partial Regex SrcAttributeRegex();

	[GeneratedRegex(@"https://gist\.github\.com/[\w-]+/[\w-]+")]
	private static partial Regex GistUrlRegex();
}
