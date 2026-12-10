using System.Text.RegularExpressions;

namespace MZikmund.Web.Core.Services.Ads;

internal enum HtmlBlockKind
{
	Element,
	Comment,
	Text,
}

/// <summary>A top-level node of an HTML fragment, as a span of the source.</summary>
internal sealed record HtmlBlock(HtmlBlockKind Kind, string Tag, int Start, int End)
{
	public int Words { get; init; }

	/// <summary>Holds an image, embed, script or control: anything an ad next to it could be mistaken for, or mis-clicked with.</summary>
	public bool HasMedia { get; init; }

	public bool EndsWithColon { get; init; }
}

/// <summary>
/// Splits rendered post HTML into its top-level blocks. Deliberately strict: anything it cannot
/// balance makes it give up, so a caller never inserts into the middle of an element.
/// </summary>
internal static partial class HtmlBlockScanner
{
	private static readonly HashSet<string> _voidTags = new(StringComparer.OrdinalIgnoreCase)
	{
		"area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr",
	};

	private static readonly HashSet<string> _rawTextTags = new(StringComparer.OrdinalIgnoreCase)
	{
		"script", "style", "textarea", "title",
	};

	public static bool TryScan(string html, out List<HtmlBlock> blocks)
	{
		blocks = new();
		var position = 0;
		while (position < html.Length)
		{
			if (char.IsWhiteSpace(html[position]))
			{
				position++;
				continue;
			}

			var start = position;
			if (html[position] != '<')
			{
				var next = html.IndexOf('<', position);
				position = next < 0 ? html.Length : next;
				blocks.Add(new(HtmlBlockKind.Text, "#text", start, position)
				{
					Words = WordRegex().Count(html.AsSpan(start, position - start)),
				});
				continue;
			}

			if (IsAt(html, position, "<!--"))
			{
				if (!TrySkipComment(html, ref position))
				{
					return false;
				}

				blocks.Add(new(HtmlBlockKind.Comment, "#comment", start, position));
				continue;
			}

			if (!TrySkipElement(html, ref position, out var tag))
			{
				return false;
			}

			blocks.Add(Describe(html, tag, start, position));
		}

		return true;
	}

	private static HtmlBlock Describe(string html, string tag, int start, int end)
	{
		var source = html[start..end];
		var text = TagRegex().Replace(NonProseRegex().Replace(source, " "), " ").TrimEnd();
		return new(HtmlBlockKind.Element, tag, start, end)
		{
			Words = WordRegex().Count(text),
			HasMedia = MediaRegex().IsMatch(source),
			EndsWithColon = text.EndsWith(':'),
		};
	}

	private static bool TrySkipComment(string html, ref int position)
	{
		var end = html.IndexOf("-->", position + 4, StringComparison.Ordinal);
		if (end < 0)
		{
			return false;
		}

		position = end + 3;
		return true;
	}

	// Skips one element with everything inside it. Fails on a stray or mismatched closing tag.
	private static bool TrySkipElement(string html, ref int position, out string tag)
	{
		tag = "";
		Stack<string> open = new();
		do
		{
			var next = html.IndexOf('<', position);
			if (next < 0)
			{
				return false;
			}

			position = next;
			if (IsAt(html, position, "<!--"))
			{
				if (!TrySkipComment(html, ref position))
				{
					return false;
				}

				continue;
			}

			if (IsAt(html, position, "</"))
			{
				if (!TryReadTag(html, ref position, out var closing, out _) || open.Count == 0 ||
					!string.Equals(open.Pop(), closing, StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}

				continue;
			}

			if (!TryReadTag(html, ref position, out var name, out var selfClosing))
			{
				return false;
			}

			if (tag.Length == 0)
			{
				tag = name.ToLowerInvariant();
			}

			if (selfClosing || _voidTags.Contains(name))
			{
				continue;
			}

			if (_rawTextTags.Contains(name))
			{
				var close = html.IndexOf("</" + name, position, StringComparison.OrdinalIgnoreCase);
				if (close < 0)
				{
					return false;
				}

				position = close;
				if (!TryReadTag(html, ref position, out _, out _))
				{
					return false;
				}

				continue;
			}

			open.Push(name);
		}
		while (open.Count > 0);

		return true;
	}

	// Reads "<name ...>" or "</name>" at position, honouring quoted attribute values.
	private static bool TryReadTag(string html, ref int position, out string name, out bool selfClosing)
	{
		name = "";
		selfClosing = false;
		var index = position + 1;
		if (index < html.Length && html[index] == '/')
		{
			index++;
		}

		var nameStart = index;
		while (index < html.Length && (char.IsAsciiLetterOrDigit(html[index]) || html[index] is '-' or ':'))
		{
			index++;
		}

		if (index == nameStart || !char.IsAsciiLetter(html[nameStart]))
		{
			return false;
		}

		name = html[nameStart..index];
		var quote = '\0';
		for (; index < html.Length; index++)
		{
			var current = html[index];
			if (quote != '\0')
			{
				if (current == quote)
				{
					quote = '\0';
				}
			}
			else if (current is '"' or '\'')
			{
				quote = current;
			}
			else if (current == '>')
			{
				selfClosing = html[index - 1] == '/';
				position = index + 1;
				return true;
			}
		}

		return false;
	}

	private static bool IsAt(string html, int position, string value) =>
		string.CompareOrdinal(html, position, value, 0, value.Length) == 0;

	[GeneratedRegex(@"<(pre|script|style|svg|iframe)\b.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
	private static partial Regex NonProseRegex();

	[GeneratedRegex(@"<!--.*?-->|<[^>]*>", RegexOptions.Singleline)]
	private static partial Regex TagRegex();

	[GeneratedRegex(@"[\p{L}\p{N}][\p{L}\p{N}'’\-]*")]
	private static partial Regex WordRegex();

	[GeneratedRegex(@"<(img|picture|svg|iframe|video|audio|object|embed|canvas|script|form|input|button|select|textarea)\b", RegexOptions.IgnoreCase)]
	private static partial Regex MediaRegex();
}
