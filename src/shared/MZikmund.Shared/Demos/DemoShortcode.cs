using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace MZikmund.Shared.Demos;

/// <summary>
/// A resolved embed, ready to render.
/// </summary>
public sealed record DemoEmbed(string Source, string Title, string? Description, int Height, bool PassesTheme, double DownloadSizeMb, string? SourceCodeUrl = null);

/// <summary>
/// Parses, validates and renders the <c>[demo name="theming" height="480"]</c> shortcode, also <c>[demo app="hello-uno"]</c>
/// for a standalone app and <c>[demo src="https://…"]</c> for any allow-listed one.
/// </summary>
public static partial class DemoShortcode
{
	public const int MinHeight = 200;
	public const int MaxHeight = 1200;
	public const int DefaultHeight = 480;

	private const string DefaultSourceTitle = "Interactive demo";

	private static readonly HashSet<string> KnownAttributes = new(StringComparer.Ordinal)
	{
		"name", "app", "src", "title", "description", "height", "size", "source",
	};

	/// <summary>
	/// Recognizes a line that is a demo shortcode. A recognized but malformed shortcode still returns true, with
	/// <paramref name="error"/> set, so the author sees what went wrong instead of the raw text.
	/// </summary>
	public static bool TryParse(string line, out IReadOnlyDictionary<string, string> attributes, out string? error)
	{
		attributes = new Dictionary<string, string>();
		error = null;

		var match = ShortcodeRegex().Match(line);
		if (!match.Success)
		{
			return false;
		}

		var body = match.Groups["body"].Value;
		Dictionary<string, string> parsed = new(StringComparer.Ordinal);
		var position = 0;
		foreach (Match attribute in AttributeRegex().Matches(body))
		{
			if (attribute.Index != position)
			{
				break;
			}

			position = attribute.Index + attribute.Length;
			var key = attribute.Groups["key"].Value;
			if (!KnownAttributes.Contains(key))
			{
				error = $"Unknown attribute \"{key}\".";
				return true;
			}

			if (!parsed.TryAdd(key, attribute.Groups["value"].Value))
			{
				error = $"Attribute \"{key}\" is set twice.";
				return true;
			}
		}

		if (!string.IsNullOrWhiteSpace(body[position..]))
		{
			error = "Attributes must look like name=\"value\".";
			return true;
		}

		attributes = parsed;
		return true;
	}

	/// <param name="catalog">The demo host's <c>demos.json</c>, or <c>null</c> when it couldn't be loaded.</param>
	public static DemoEmbed Resolve(IReadOnlyDictionary<string, string> attributes, DemoEmbedOptions options, DemoCatalog? catalog)
	{
		attributes.TryGetValue("name", out var name);
		attributes.TryGetValue("app", out var app);
		attributes.TryGetValue("src", out var src);
		if (new[] { name, app, src }.Count(value => !string.IsNullOrWhiteSpace(value)) != 1)
		{
			throw new DemoShortcodeException("Set exactly one of name=\"…\", app=\"…\" or src=\"…\".");
		}

		var height = ParseHeight(attributes);
		var size = ParseSize(attributes);
		var sourceCode = ParseSourceCode(attributes);
		attributes.TryGetValue("title", out var title);
		attributes.TryGetValue("description", out var description);

		if (string.IsNullOrWhiteSpace(src))
		{
			if (!TryGetBaseUri(options, out var baseUri))
			{
				throw new DemoShortcodeException("Demos:BaseUrl is not configured.");
			}

			if (catalog is null)
			{
				throw new DemoShortcodeException("The demo catalog (demos.json) couldn't be loaded.");
			}

			var root = baseUri.AbsoluteUri.TrimEnd('/');
			// Blob Storage has no default document, so a folder URL would 404.
			string source;
			DemoInfo demo;
			if (!string.IsNullOrWhiteSpace(name))
			{
				demo = catalog.Find(name.Trim()) ?? throw new DemoShortcodeException($"Unknown demo \"{name}\".");
				source = $"{root}/index.html?demo={Uri.EscapeDataString(demo.Name)}";
			}
			else
			{
				demo = catalog.FindApp(app!.Trim()) ?? throw new DemoShortcodeException($"Unknown app \"{app}\".");
				source = $"{root}/standalone/{Uri.EscapeDataString(demo.Name)}/index.html";
			}

			return new(
				source,
				NonEmpty(title) ?? demo.Title,
				NonEmpty(description) ?? NonEmpty(demo.Description),
				height ?? Math.Clamp(demo.Height, MinHeight, MaxHeight),
				true,
				size ?? demo.DownloadSizeMb ?? options.DownloadSizeMb,
				sourceCode ?? (TryParseHttpsLink(demo.SourceUrl, out var manifestSource) ? manifestSource.AbsoluteUri : null));
		}

		var uri = ValidateSource(src!, options);
		return new(uri.AbsoluteUri, NonEmpty(title) ?? DefaultSourceTitle, NonEmpty(description), height ?? DefaultHeight, false, size ?? options.DownloadSizeMb, sourceCode);
	}

	public static string Render(DemoEmbed embed, string? extraAttributes = null)
	{
		var source = Encode(embed.Source);
		var sourceCode = embed.SourceCodeUrl is { } url ? Encode(url) : null;
		StringBuilder html = new();
		html.Append("<figure").Append(extraAttributes)
			.Append(" class=\"demo-embed\" data-demo-src=\"").Append(source)
			.Append("\" data-demo-title=\"").Append(Encode(embed.Title))
			.Append("\" data-demo-theme=\"").Append(embed.PassesTheme ? "true" : "false").Append('"');

		if (sourceCode is not null)
		{
			html.Append(" data-demo-source=\"").Append(sourceCode).Append('"');
		}

		html.Append(" style=\"--demo-height: ").Append(embed.Height.ToString(CultureInfo.InvariantCulture)).Append("px\">")
			.Append("<div class=\"demo-embed__poster\">")
			.Append("<p class=\"demo-embed__eyebrow\"><svg class=\"icon\" aria-hidden=\"true\"><use href=\"#i-lightning-charge\"></use></svg>")
			.Append("Interactive demo · Uno Platform WebAssembly</p>")
			.Append("<p class=\"demo-embed__title\">").Append(Encode(embed.Title)).Append("</p>");

		if (embed.Description is { } description)
		{
			html.Append("<p class=\"demo-embed__description\">").Append(Encode(description)).Append("</p>");
		}

		html.Append("<div class=\"demo-embed__actions\">")
			.Append("<button type=\"button\" class=\"btn btn--accent demo-embed__run\" hidden>")
			.Append("<svg class=\"icon\" aria-hidden=\"true\"><use href=\"#i-play-fill\"></use></svg><span>Run interactive demo</span></button>")
			.Append("<a class=\"btn btn--standard demo-embed__open\" href=\"").Append(source).Append("\" target=\"_blank\" rel=\"noopener\">")
			.Append("<svg class=\"icon\" aria-hidden=\"true\"><use href=\"#i-box-arrow-up-right\"></use></svg><span>Open in new tab</span></a>");

		if (sourceCode is not null)
		{
			html.Append("<a class=\"btn btn--standard demo-embed__source\" href=\"").Append(sourceCode).Append("\" target=\"_blank\" rel=\"noopener\">")
				.Append("<svg class=\"icon\" aria-hidden=\"true\"><use href=\"#i-code-slash\"></use></svg><span>View source</span></a>");
		}

		html.Append("</div>")
			.Append("<p class=\"demo-embed__note\">").Append(Encode(SizeNote(embed.DownloadSizeMb))).Append("</p>")
			.Append("</div></figure>");
		return html.ToString();
	}

	public static string RenderError(string message, string? extraAttributes = null) =>
		$"<div{extraAttributes} class=\"demo-embed demo-embed--error\" role=\"note\"><strong>Demo unavailable.</strong> {Encode(message)}</div>";

	private static Uri ValidateSource(string src, DemoEmbedOptions options)
	{
		if (!Uri.TryCreate(src.Trim(), UriKind.Absolute, out var uri)
			|| !(uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)))
		{
			throw new DemoShortcodeException("The demo source must be an absolute https URL.");
		}

		var allowed = options.AllowedHosts.Any(host => string.Equals(host, uri.Host, StringComparison.OrdinalIgnoreCase))
			|| (TryGetBaseUri(options, out var baseUri) && string.Equals(baseUri.Host, uri.Host, StringComparison.OrdinalIgnoreCase));
		if (!allowed)
		{
			throw new DemoShortcodeException($"Demos from \"{uri.Host}\" are not allowed. Add the host to Demos:AllowedHosts.");
		}

		return uri;
	}

	// Only a link, so no allow-list: it just has to be a real https address.
	private static string? ParseSourceCode(IReadOnlyDictionary<string, string> attributes)
	{
		if (!attributes.TryGetValue("source", out var value))
		{
			return null;
		}

		return TryParseHttpsLink(value, out var uri)
			? uri.AbsoluteUri
			: throw new DemoShortcodeException("The source link must be an absolute https URL.");
	}

	private static bool TryParseHttpsLink(string? value, out Uri uri) =>
		Uri.TryCreate(value?.Trim(), UriKind.Absolute, out uri!) && uri.Scheme == Uri.UriSchemeHttps;

	private static bool TryGetBaseUri(DemoEmbedOptions options, out Uri baseUri) =>
		Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out baseUri!)
		&& (baseUri.Scheme == Uri.UriSchemeHttps || baseUri.Scheme == Uri.UriSchemeHttp);

	private static int? ParseHeight(IReadOnlyDictionary<string, string> attributes)
	{
		if (!attributes.TryGetValue("height", out var value))
		{
			return null;
		}

		if (!int.TryParse(value.Trim().TrimEnd('p', 'x'), NumberStyles.None, CultureInfo.InvariantCulture, out var height))
		{
			throw new DemoShortcodeException($"Height \"{value}\" is not a number of pixels.");
		}

		return Math.Clamp(height, MinHeight, MaxHeight);
	}

	private static double? ParseSize(IReadOnlyDictionary<string, string> attributes)
	{
		if (!attributes.TryGetValue("size", out var value))
		{
			return null;
		}

		if (!double.TryParse(value.Trim(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var size))
		{
			throw new DemoShortcodeException($"Size \"{value}\" is not a number of megabytes.");
		}

		return size;
	}

	private static string SizeNote(double sizeMb) =>
		sizeMb > 0
			? $"Nothing loads until you click. The demo then downloads about {sizeMb.ToString("0.#", CultureInfo.InvariantCulture)} MB."
			: "Nothing loads until you click.";

	private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

	private static string Encode(string value) => WebUtility.HtmlEncode(value);

	// The body allows "]" inside quoted values, so a title like "a [b]" still works.
	[GeneratedRegex("""^\[demo(?<body>(?:\s(?:[^\]"']|"[^"]*"|'[^']*')*)?)\]\s*$""", RegexOptions.CultureInvariant)]
	private static partial Regex ShortcodeRegex();

	[GeneratedRegex("""\s*(?<key>[A-Za-z][\w-]*)\s*=\s*(?:"(?<value>[^"]*)"|'(?<value>[^']*)')""", RegexOptions.CultureInvariant)]
	private static partial Regex AttributeRegex();
}

public sealed class DemoShortcodeException(string message) : Exception(message);
