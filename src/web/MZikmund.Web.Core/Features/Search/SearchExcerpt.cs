using MZikmund.DataContracts.Search;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// Cuts result text down to size and marks the words that matched. The output is plain-text
/// runs, never markup, so whoever renders it decides how to escape and highlight.
/// </summary>
public static class SearchExcerpt
{
	public const int DefaultLength = 200;

	private const string Ellipsis = "…";

	/// <summary>
	/// Splits the whole text into matching and non-matching runs.
	/// </summary>
	public static IReadOnlyList<SearchTextSegment> Highlight(string? text, IReadOnlyList<SearchQueryTerm> terms) =>
		Highlight(text ?? "", 0, text?.Length ?? 0, terms, false, false);

	/// <summary>
	/// Takes about <paramref name="maxLength"/> characters around <paramref name="offset"/>,
	/// cut at word boundaries, with an ellipsis on each side that was trimmed.
	/// </summary>
	public static IReadOnlyList<SearchTextSegment> Around(
		string? text,
		int offset,
		IReadOnlyList<SearchQueryTerm> terms,
		int maxLength = DefaultLength)
	{
		text ??= "";
		if (text.Length <= maxLength)
		{
			return Highlight(text, 0, text.Length, terms, false, false);
		}

		// A quarter of the window is lead-in, so the match reads in context.
		var start = Math.Clamp(offset - maxLength / 4, 0, text.Length - maxLength);
		if (start > 0)
		{
			var boundary = text.IndexOf(' ', start);
			start = boundary >= 0 && boundary < offset ? boundary + 1 : Math.Min(offset, start);
		}

		var end = Math.Min(text.Length, start + maxLength);
		if (end < text.Length)
		{
			var boundary = text.LastIndexOf(' ', end, end - start);
			if (boundary > start + maxLength / 2)
			{
				end = boundary;
			}
		}

		return Highlight(text, start, end, terms, start > 0, end < text.Length);
	}

	private static List<SearchTextSegment> Highlight(
		string text,
		int start,
		int end,
		IReadOnlyList<SearchQueryTerm> terms,
		bool leadingEllipsis,
		bool trailingEllipsis)
	{
		List<SearchTextSegment> segments = new();
		var window = text[start..end].Trim();
		if (window.Length == 0)
		{
			return segments;
		}

		var position = 0;
		foreach (var token in SearchText.Tokenize(window))
		{
			if (!IsMatch(token.Term, terms))
			{
				continue;
			}

			if (token.Start > position)
			{
				segments.Add(new(window[position..token.Start], false));
			}

			segments.Add(new(window.Substring(token.Start, token.Length), true));
			position = token.Start + token.Length;
		}

		if (position < window.Length)
		{
			segments.Add(new(window[position..], false));
		}

		if (leadingEllipsis)
		{
			segments.Insert(0, new(Ellipsis, false));
		}

		if (trailingEllipsis)
		{
			segments.Add(new(Ellipsis, false));
		}

		return Merge(segments);
	}

	private static bool IsMatch(string term, IReadOnlyList<SearchQueryTerm> terms)
	{
		foreach (var queryTerm in terms)
		{
			if (queryTerm.Matches(term))
			{
				return true;
			}
		}

		return false;
	}

	private static List<SearchTextSegment> Merge(List<SearchTextSegment> segments)
	{
		List<SearchTextSegment> merged = new(segments.Count);
		foreach (var segment in segments)
		{
			if (merged.Count > 0 && merged[^1].IsMatch == segment.IsMatch)
			{
				merged[^1] = new(merged[^1].Text + segment.Text, segment.IsMatch);
			}
			else
			{
				merged.Add(segment);
			}
		}

		return merged;
	}
}
