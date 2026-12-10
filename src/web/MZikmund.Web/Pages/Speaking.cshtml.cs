using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Core.Content;
using MZikmund.Web.Core.Features.Speaking;

namespace MZikmund.Web.Pages;

public class SpeakingModel : PageModel
{
	private readonly IMediator _mediator;

	public SpeakingModel(IMediator mediator) => _mediator = mediator;

	[BindProperty(SupportsGet = true)]
	public string? Topic { get; set; }

	public SpeakingOverview Overview { get; private set; } = null!;

	public string? EventsJsonLd { get; private set; }

	public async Task OnGetAsync()
	{
		Overview = await _mediator.Send(new GetSpeakingOverviewQuery(Topic));

		var baseUrl = Request.GetBaseUrl() ?? "";
		EventsJsonLd = SpeakingJsonLd.BuildUpcomingEvents(Overview.Upcoming, $"{baseUrl}/speaking", SpeakerProfile.Name, baseUrl);
	}
}
