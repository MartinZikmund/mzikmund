using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Features.ErrorPages;

namespace MZikmund.Web.Pages;

/// <summary>
/// Where the short-link domain sends visitors whose slug matched nothing.
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class LinkNotFoundModel : PageModel
{
	private const int MaxShownSlugLength = 80;

	private readonly ShortLinksOptions _options;

	public LinkNotFoundModel(IOptions<ShortLinksOptions> options) => _options = options.Value;

	public ErrorPanelModel Panel { get; private set; } = null!;

	public void OnGet(string? slug)
	{
		Response.StatusCode = StatusCodes.Status404NotFound;

		slug = slug?.Trim('/');
		var hasSlug = !string.IsNullOrWhiteSpace(slug) && !string.IsNullOrEmpty(_options.Host);
		var shown = hasSlug && slug!.Length > MaxShownSlugLength ? slug[..MaxShownSlugLength] + "…" : slug;

		Panel = new()
		{
			Content = ErrorPageContent.For(StatusCodes.Status404NotFound) with
			{
				Title = "This short link leads nowhere",
				Lead = hasSlug
					? $"{_options.Host}/{shown} does not point at anything. It may have a typo, or the link has been retired. A search might find what you were after."
					: "That short link does not point at anything. It may have a typo, or the link has been retired. A search might find what you were after.",
				ShowRecentPosts = false,
			},
			SearchQuery = hasSlug ? ErrorSearchWords.FromPath("/" + slug) : string.Empty,
		};
	}
}
