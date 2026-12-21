using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using MZikmund.DataContracts.Stats;
using MZikmund.Web.Controllers.Admin;
using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Tests.Controllers.Admin;

public class StatsAdminControllerTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 21, 23, 30, 0, TimeSpan.Zero);
	private static readonly DateOnly Today = new(2026, 12, 21);

	private static StatsAdminController CreateController(Mock<IMediator> mediator)
	{
		Mock<IDateProvider> clock = new();
		clock.SetupGet(c => c.UtcNow).Returns(Now);
		return new(mediator.Object, clock.Object);
	}

	private static SiteStatsDto Stats(DateOnly from, DateOnly to) => new()
	{
		From = from,
		To = to,
		Total = new(0, 0),
		Web = new(0, 0),
		App = new(0, 0),
		Daily = [],
		TopPosts = [],
		CommentCount = 0,
		PublishingCalendar = [],
	};

	[Fact]
	public async Task NoRange_DefaultsToTheLast30DaysIncludingToday()
	{
		Mock<IMediator> mediator = new();
		GetSiteStatsQuery expected = new(Today.AddDays(-29), Today);
		var stats = Stats(expected.From, expected.To);
		mediator.Setup(m => m.Send(expected, It.IsAny<CancellationToken>())).ReturnsAsync(stats);

		var result = await CreateController(mediator).Get(null, null);

		Assert.Same(stats, Assert.IsType<OkObjectResult>(result).Value);
	}

	[Fact]
	public async Task OnlyFrom_RunsToToday()
	{
		Mock<IMediator> mediator = new();
		GetSiteStatsQuery expected = new(Today.AddDays(-6), Today);
		mediator.Setup(m => m.Send(expected, It.IsAny<CancellationToken>())).ReturnsAsync(Stats(expected.From, expected.To));

		var result = await CreateController(mediator).Get(Today.AddDays(-6), null);

		Assert.IsType<OkObjectResult>(result);
		mediator.Verify(m => m.Send(expected, It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task ExplicitRange_IsPassedThrough()
	{
		Mock<IMediator> mediator = new();
		GetSiteStatsQuery expected = new(new(2026, 1, 1), new(2026, 3, 31));
		mediator.Setup(m => m.Send(expected, It.IsAny<CancellationToken>())).ReturnsAsync(Stats(expected.From, expected.To));

		var result = await CreateController(mediator).Get(expected.From, expected.To);

		Assert.IsType<OkObjectResult>(result);
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(StatsAdminController.MaxRangeDays)]
	public async Task InvalidRange_IsABadRequest(int extraDays)
	{
		Mock<IMediator> mediator = new();
		DateOnly from = new(2026, 1, 10);

		var result = await CreateController(mediator).Get(from, from.AddDays(extraDays));

		Assert.IsType<BadRequestObjectResult>(result);
		mediator.Verify(m => m.Send(It.IsAny<GetSiteStatsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	public void Controller_RequiresTheAdminPolicy()
	{
		var attribute = Assert.Single(typeof(StatsAdminController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Cast<AuthorizeAttribute>());

		Assert.Equal("AdminPolicy", attribute.Policy);
	}
}
