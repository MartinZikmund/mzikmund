using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using MZikmund.Web.Configuration;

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

	/// <summary>The short URL that was followed, when the request names one.</summary>
	public string? ShortUrl { get; private set; }

	public void OnGet(string? slug)
	{
		Response.StatusCode = StatusCodes.Status404NotFound;

		slug = slug?.Trim('/');
		if (!string.IsNullOrWhiteSpace(slug) && !string.IsNullOrEmpty(_options.Host))
		{
			if (slug.Length > MaxShownSlugLength)
			{
				slug = slug[..MaxShownSlugLength] + "…";
			}

			ShortUrl = $"{_options.Host}/{slug}";
		}
	}
}
