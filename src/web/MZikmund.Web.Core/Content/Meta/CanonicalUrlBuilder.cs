using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace MZikmund.Web.Core.Content.Meta;

public static class CanonicalUrlBuilder
{
	public const string PageNumberQueryKey = "pageNumber";

	/// <summary>
	/// Builds the absolute canonical URL: lowercase path, no trailing slash,
	/// and only the page number (when above 1) kept from the query.
	/// </summary>
	public static string Build(Uri siteUrl, PathString path, IQueryCollection? query)
	{
		var canonical = siteUrl.GetLeftPart(UriPartial.Authority) + NormalizePath(path);

		if (query is not null &&
			query.TryGetValue(PageNumberQueryKey, out var pageValues) &&
			int.TryParse(pageValues.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var pageNumber) &&
			pageNumber > 1)
		{
			canonical += $"?{PageNumberQueryKey}={pageNumber.ToString(CultureInfo.InvariantCulture)}";
		}

		return canonical;
	}

	/// <summary>
	/// Lowercases the path and trims trailing slashes, keeping "/" for the root. The result is URL-encoded.
	/// </summary>
	public static string NormalizePath(PathString path)
	{
		var trimmed = path.Value?.TrimEnd('/');
		if (string.IsNullOrEmpty(trimmed))
		{
			return "/";
		}

		return new PathString(trimmed.ToLowerInvariant()).ToUriComponent();
	}
}
