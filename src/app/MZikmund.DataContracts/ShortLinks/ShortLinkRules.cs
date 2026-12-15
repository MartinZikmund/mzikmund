namespace MZikmund.DataContracts.ShortLinks;

public static class ShortLinkRules
{
	public const int MaxSlugLength = 64;

	public const int MaxTargetUrlLength = 2048;

	public static string NormalizeSlug(string? slug) => (slug ?? "").Trim().Trim('/').ToLowerInvariant();

	/// <summary>Lowercase letters, digits, '-' and '_'; starts and ends with a letter or digit.</summary>
	public static bool IsValidSlug(string slug)
	{
		if (slug.Length is 0 or > MaxSlugLength || !IsLetterOrDigit(slug[0]) || !IsLetterOrDigit(slug[^1]))
		{
			return false;
		}

		foreach (var c in slug)
		{
			if (!IsLetterOrDigit(c) && c != '-' && c != '_')
			{
				return false;
			}
		}

		return true;
	}

	/// <summary>An absolute http(s) URL, or a site-relative path such as <c>/speaking</c>.</summary>
	public static bool IsValidTargetUrl(string? targetUrl)
	{
		if (string.IsNullOrWhiteSpace(targetUrl) || targetUrl.Length > MaxTargetUrlLength)
		{
			return false;
		}

		if (targetUrl.StartsWith('/'))
		{
			return !targetUrl.StartsWith("//", StringComparison.Ordinal) && !targetUrl.Contains('\\');
		}

		return Uri.TryCreate(targetUrl, UriKind.Absolute, out var uri)
			&& (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
	}

	private static bool IsLetterOrDigit(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9');
}
