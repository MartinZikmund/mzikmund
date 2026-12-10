using MediatR;
using Microsoft.AspNetCore.Mvc;
using MZikmund.DataContracts.Search;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Controllers;

/// <summary>
/// Site search over posts, apps, tags and categories.
/// </summary>
[ApiController]
[Route("api/v1/search")]
public class SearchController : ControllerBase
{
	public const int DefaultLimit = 10;
	public const int MaxLimit = 50;

	private readonly IMediator _mediator;

	public SearchController(IMediator mediator) => _mediator = mediator;

	/// <summary>
	/// Searches the site.
	/// </summary>
	/// <param name="q">Query text. Every word must match; the words may be prefixes.</param>
	/// <param name="limit">Number of results to return (1-50).</param>
	/// <param name="offset">Number of results to skip.</param>
	[HttpGet]
	[ProducesResponseType<SearchResponse>(StatusCodes.Status200OK)]
	[ResponseCache(NoStore = true)]
	public async Task<ActionResult<SearchResponse>> Search(
		[FromQuery] string? q,
		[FromQuery] int limit = DefaultLimit,
		[FromQuery] int offset = 0) =>
		Ok(await _mediator.Send(
			new SearchQuery(q, Math.Max(0, offset), Math.Clamp(limit, 1, MaxLimit)),
			HttpContext.RequestAborted));
}
