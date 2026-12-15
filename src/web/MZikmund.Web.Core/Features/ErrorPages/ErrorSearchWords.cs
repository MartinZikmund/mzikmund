using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Features.ErrorPages;

/// <summary>
/// Guesses what a visitor was looking for from the URL that did not work, so the 404 page
/// can offer a search that is already filled in.
/// </summary>
public static class ErrorSearchWords
{
	public const int MaxLength = SearchIndex.MaxQueryLength;

	private const int MaxWords = 6;

	private static readonly string[] FileExtensions = [".html", ".htm", ".aspx", ".asp", ".php", ".jsp", ".cshtml", ".xml", ".txt"];

	// Path furniture that says nothing about the topic.
	private static readonly HashSet<string> NoiseWords = new(StringComparer.Ordinal)
	{
		"blog", "post", "posts", "index", "default", "amp", "www",
	};

	public static string FromPath(string? pathAndQuery)
	{
		if (string.IsNullOrEmpty(pathAndQuery))
		{
			return string.Empty;
		}

		var queryStart = pathAndQuery.IndexOfAny(['?', '#']);
		var path = queryStart >= 0 ? pathAndQuery[..queryStart] : pathAndQuery;
		path = Unescape(path);
		path = StripFileExtension(path);

		List<string> words = new();
		foreach (var word in path.Split(Separators(path), StringSplitOptions.RemoveEmptyEntries))
		{
			var lower = word.ToLowerInvariant();
			if (lower.Length < 2 ||
				lower.All(char.IsDigit) ||
				SearchText.IsStopWord(lower) ||
				NoiseWords.Contains(lower) ||
				words.Contains(lower))
			{
				continue;
			}

			words.Add(lower);
			if (words.Count == MaxWords)
			{
				break;
			}
		}

		var result = string.Join(' ', words);
		return result.Length <= MaxLength ? result : result[..MaxLength].TrimEnd();
	}

	private static string Unescape(string path)
	{
		try
		{
			return Uri.UnescapeDataString(path);
		}
		catch (Exception)
		{
			return path;
		}
	}

	private static string StripFileExtension(string path)
	{
		foreach (var extension in FileExtensions)
		{
			if (path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
			{
				return path[..^extension.Length];
			}
		}

		return path;
	}

	// Everything that is not a letter or digit separates words.
	private static char[] Separators(string path) =>
		path.Where(c => !char.IsLetterOrDigit(c)).Distinct().ToArray();
}
