using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Controllers.Admin;

/// <summary>
/// Dashboard statistics for the admin.
/// </summary>
[ApiController]
[Authorize(Policy = "AdminPolicy")]
[Route("api/v1/admin/stats")]
public class StatsAdminController : Controller
{
	public const int DefaultRangeDays = 30;

	public const int MaxRangeDays = 366;

	private readonly IMediator _mediator;
	private readonly IDateProvider _dateProvider;

	public StatsAdminController(IMediator mediator, IDateProvider dateProvider)
	{
		_mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
		_dateProvider = dateProvider ?? throw new ArgumentNullException(nameof(dateProvider));
	}

	/// <summary>
	/// Gets the stats for an inclusive range of UTC days; the last 30 days by default.
	/// </summary>
	/// <param name="from">First day, yyyy-MM-dd.</param>
	/// <param name="to">Last day, yyyy-MM-dd. Defaults to today.</param>
	[HttpGet]
	[Route("")]
	public async Task<IActionResult> Get([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
	{
		var lastDay = to ?? DateOnly.FromDateTime(_dateProvider.UtcNow.UtcDateTime);
		var firstDay = from ?? lastDay.AddDays(-(DefaultRangeDays - 1));
		var days = lastDay.DayNumber - firstDay.DayNumber + 1;
		if (days is < 1 or > MaxRangeDays)
		{
			return BadRequest($"The range must cover 1 to {MaxRangeDays} days.");
		}

		return Ok(await _mediator.Send(new GetSiteStatsQuery(firstDay, lastDay)));
	}
}
