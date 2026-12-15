namespace MZikmund.Web.Core.Features.ErrorPages;

/// <summary>
/// What the error page says for a status code. Pure data, so it renders even when everything else is down.
/// </summary>
public sealed record ErrorPageContent
{
	public required int StatusCode { get; init; }

	public required ErrorPageKind Kind { get; init; }

	public required string Title { get; init; }

	public required string Lead { get; init; }

	public bool CanRetry { get; init; }

	public bool ShowRecentPosts { get; init; }

	public bool ShowRequestId { get; init; }

	public static ErrorPageContent For(int statusCode)
	{
		if (statusCode is < 400 or >= 600)
		{
			statusCode = 500;
		}

		return statusCode switch
		{
			404 or 410 => new()
			{
				StatusCode = statusCode,
				Kind = ErrorPageKind.NotFound,
				Title = "This page took a wrong turn",
				Lead = "Nothing lives at this address. The link may have a typo, or the page has moved on to a better place. A search might find what you were after.",
				ShowRecentPosts = true,
			},
			401 or 403 => new()
			{
				StatusCode = statusCode,
				Kind = ErrorPageKind.Forbidden,
				Title = "This door stays locked",
				Lead = "You are not allowed in here, or you would need to sign in first. If you think that is a mistake, get in touch and I will have a look.",
			},
			502 or 503 or 504 => new()
			{
				StatusCode = statusCode,
				Kind = ErrorPageKind.Unavailable,
				Title = "Back in a minute",
				Lead = "The site is busy or restarting and could not answer in time. This usually clears up quickly, so try again in a moment.",
				CanRetry = true,
				ShowRequestId = true,
			},
			_ when statusCode >= 500 => new()
			{
				StatusCode = statusCode,
				Kind = ErrorPageKind.ServerError,
				Title = "The server dropped the bricks",
				Lead = "Something broke on my side while loading this page. It is not you, and the error has been logged. Try again in a moment.",
				CanRetry = true,
				ShowRequestId = true,
			},
			_ => new()
			{
				StatusCode = statusCode,
				Kind = ErrorPageKind.Generic,
				Title = "That did not work",
				Lead = $"The server could not handle this request (error {statusCode}). Check the address and try again, or pick up from one of the places below.",
			},
		};
	}
}
