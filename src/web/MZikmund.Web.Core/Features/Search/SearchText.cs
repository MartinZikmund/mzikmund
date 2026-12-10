using System.Globalization;
using System.Text;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// Text analysis shared by indexing, querying and highlighting, so all three agree on what a word is.
/// </summary>
public static class SearchText
{
	/// <summary>
	/// Shorter words have too many neighbours one edit away to guess a typo reliably.
	/// </summary>
	public const int FuzzyMinLength = 5;

	private const int MaxTermLength = 40;

	private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
	{
		"a", "an", "and", "are", "as", "at", "be", "by", "for", "from", "how", "in", "is", "it",
		"of", "on", "or", "that", "the", "this", "to", "was", "what", "with",
	};

	public static bool IsStopWord(string term) => StopWords.Contains(term);

	/// <summary>
	/// Lower-cases and strips diacritics, so "Česky" and "cesky" compare equal.
	/// </summary>
	public static string Fold(ReadOnlySpan<char> value)
	{
		if (Ascii.IsValid(value))
		{
			return string.Create(value.Length, value, static (target, source) => source.ToLowerInvariant(target));
		}

		var decomposed = value.ToString().Normalize(NormalizationForm.FormD);
		StringBuilder builder = new(decomposed.Length);
		foreach (var c in decomposed)
		{
			if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
			{
				builder.Append(char.ToLowerInvariant(c));
			}
		}

		return builder.ToString();
	}

	/// <summary>
	/// Splits text into words of letters and digits. "C#" and "C++" stay whole, and an apostrophe
	/// inside a word is dropped ("don't" becomes "dont").
	/// </summary>
	public static List<SearchToken> Tokenize(string? text)
	{
		List<SearchToken> tokens = new();
		if (string.IsNullOrEmpty(text))
		{
			return tokens;
		}

		var i = 0;
		while (i < text.Length)
		{
			if (!char.IsLetterOrDigit(text[i]))
			{
				i++;
				continue;
			}

			var start = i;
			var hasApostrophe = false;
			while (i < text.Length)
			{
				if (char.IsLetterOrDigit(text[i]))
				{
					i++;
				}
				else if (IsApostrophe(text[i]) && i + 1 < text.Length && char.IsLetter(text[i + 1]))
				{
					hasApostrophe = true;
					i++;
				}
				else
				{
					break;
				}
			}

			// Language names: C#, F#, C++.
			if (i - start <= 2)
			{
				while (i < text.Length && text[i] is '#' or '+')
				{
					i++;
				}
			}

			var length = i - start;
			if (length > MaxTermLength)
			{
				continue;
			}

			var term = Fold(text.AsSpan(start, length));
			if (hasApostrophe)
			{
				term = term.Replace("'", "", StringComparison.Ordinal).Replace("’", "", StringComparison.Ordinal);
			}

			tokens.Add(new(term, start, length));
		}

		return tokens;
	}

	/// <summary>
	/// Whether two terms are at most one insertion, deletion, substitution or adjacent swap apart.
	/// </summary>
	public static bool IsWithinOneEdit(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
	{
		if (a.Length > b.Length)
		{
			var swap = a;
			a = b;
			b = swap;
		}

		if (b.Length - a.Length > 1)
		{
			return false;
		}

		var i = a.CommonPrefixLength(b);
		if (i == a.Length)
		{
			return true;
		}

		if (a.Length < b.Length)
		{
			return a[i..].SequenceEqual(b[(i + 1)..]);
		}

		if (a[(i + 1)..].SequenceEqual(b[(i + 1)..]))
		{
			return true;
		}

		return i + 1 < a.Length && a[i] == b[i + 1] && a[i + 1] == b[i] && a[(i + 2)..].SequenceEqual(b[(i + 2)..]);
	}

	private static bool IsApostrophe(char c) => c is '\'' or '’';
}
