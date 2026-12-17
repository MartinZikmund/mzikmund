namespace MZikmund.Services.PostLinks;

public enum PostLinkKind
{
	/// <summary>Let the embed load it.</summary>
	Allow,

	/// <summary>Open the post natively.</summary>
	OpenPost,

	/// <summary>Cancel and hand it to the default browser or mail app.</summary>
	OpenExternal,

	/// <summary>Cancel and do nothing.</summary>
	Ignore,
}

public readonly record struct PostLinkAction(PostLinkKind Kind, string? RouteName = null, Uri? Uri = null);

/// <summary>
/// Decides what to do with a link tapped inside the post embed.
/// </summary>
public static class PostLinkClassifier
{
	// Single-segment pages under /blog that are not posts.
	private static readonly string[] _nonPostSegments = ["categories", "tags", "preview"];

	public static PostLinkAction Classify(Uri embedUrl, Uri webUrl, Uri candidate)
	{
		if (!candidate.IsAbsoluteUri)
		{
			return new(PostLinkKind.Ignore);
		}

		if (candidate.Scheme == "about")
		{
			return new(PostLinkKind.Allow);
		}

		if (candidate.Scheme is not ("http" or "https" or "mailto" or "tel"))
		{
			return new(PostLinkKind.Ignore);
		}

		if (candidate.Scheme is "http" or "https")
		{
			if (IsSameDocument(embedUrl, candidate))
			{
				return new(PostLinkKind.Allow);
			}

			if (TryGetPostRouteName(webUrl, candidate, out var routeName))
			{
				return new(PostLinkKind.OpenPost, RouteName: routeName);
			}
		}

		return new(PostLinkKind.OpenExternal, Uri: candidate);
	}

	private static bool IsSameDocument(Uri embedUrl, Uri candidate) =>
		Uri.Compare(embedUrl, candidate, UriComponents.SchemeAndServer | UriComponents.PathAndQuery, UriFormat.UriEscaped, StringComparison.OrdinalIgnoreCase) == 0;

	private static bool TryGetPostRouteName(Uri webUrl, Uri candidate, out string routeName)
	{
		routeName = "";
		if (!candidate.Host.Equals(webUrl.Host, StringComparison.OrdinalIgnoreCase) ||
			candidate.Port != webUrl.Port)
		{
			return false;
		}

		var segments = candidate.AbsolutePath.Trim('/').Split('/');
		if (segments.Length != 2 ||
			!segments[0].Equals("blog", StringComparison.OrdinalIgnoreCase) ||
			segments[1].Length == 0 ||
			_nonPostSegments.Contains(segments[1], StringComparer.OrdinalIgnoreCase))
		{
			return false;
		}

		routeName = Uri.UnescapeDataString(segments[1]);
		return true;
	}
}
