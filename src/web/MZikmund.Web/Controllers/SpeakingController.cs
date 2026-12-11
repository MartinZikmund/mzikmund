using MediatR;
using Microsoft.AspNetCore.Mvc;
using MZikmund.DataContracts.Speaking;
using MZikmund.Web.Core.Features.Speaking;

namespace MZikmund.Web.Controllers;

/// <summary>
/// Talks and offered sessions from the Speaking page.
/// </summary>
[ApiController]
[Route("api/v1/speaking")]
public class SpeakingController : ControllerBase
{
	private readonly IMediator _mediator;

	public SpeakingController(IMediator mediator) => _mediator = mediator;

	/// <summary>
	/// Gets every talk, split into upcoming and past around today's UTC date.
	/// </summary>
	[HttpGet]
	[ProducesResponseType<SpeakingDto>(StatusCodes.Status200OK)]
	[ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
	public async Task<ActionResult<SpeakingDto>> GetSpeaking()
	{
		var overview = await _mediator.Send(new GetSpeakingOverviewQuery(null), HttpContext.RequestAborted);
		return Ok(SpeakingDtoMapper.ToDto(overview));
	}
}
