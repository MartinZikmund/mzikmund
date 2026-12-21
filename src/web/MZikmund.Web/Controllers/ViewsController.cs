using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Infrastructure;

namespace MZikmund.Web.Controllers;

/// <summary>
/// Receives the view beacon sent by post pages. Nothing about the reader is stored.
/// </summary>
[ApiController]
[Route("api/v1/views")]
public class ViewsController : ControllerBase
{
	private readonly IMediator _mediator;

	public ViewsController(IMediator mediator) =>
		_mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

	/// <summary>
	/// Counts one read of a post. Always answers 204, counted or not.
	/// </summary>
	[HttpPost]
	[Route("")]
	[EnableRateLimiting(RateLimitPolicies.PostView)]
	public async Task<IActionResult> Record([FromBody] PostViewRequest request)
	{
		if (request.PostId != Guid.Empty)
		{
			var source = string.Equals(request.Source, "app", StringComparison.OrdinalIgnoreCase)
				? PostViewSource.App
				: PostViewSource.Web;
			await _mediator.Send(new RecordPostViewCommand(
				request.PostId,
				source,
				ViewerIp.Resolve(HttpContext),
				Request.Headers.UserAgent.ToString()));
		}

		return NoContent();
	}
}

/// <summary>
/// Body of a view beacon.
/// </summary>
public class PostViewRequest
{
	public Guid PostId { get; set; }

	/// <summary><c>app</c> for the app's embed page, anything else means the website.</summary>
	public string? Source { get; set; }
}
