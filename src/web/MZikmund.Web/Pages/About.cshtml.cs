using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Core.Content;
using MZikmund.Web.Core.Content.About;
using MZikmund.Web.Core.Content.Meta;
using MZikmund.Web.Core.Services.OpenSource;

namespace MZikmund.Web.Pages;

public class AboutModel : PageModel
{
	private readonly IOpenSourceStatsService _statsService;
	private readonly JsonLdContext _jsonLd;

	public AboutModel(IOpenSourceStatsService statsService, JsonLdContext jsonLd)
	{
		_statsService = statsService;
		_jsonLd = jsonLd;
	}

	public OpenSourceStats Stats { get; private set; } = OpenSourceStats.Fallback;

	public async Task OnGetAsync(CancellationToken cancellationToken)
	{
		Stats = await _statsService.GetStatsAsync(cancellationToken);
		if (Request.GetBaseUrl() is { } baseUrl)
		{
			_jsonLd.Add(AboutContent.ProfilePage(baseUrl, SocialLinks.Urls));
		}
	}
}
