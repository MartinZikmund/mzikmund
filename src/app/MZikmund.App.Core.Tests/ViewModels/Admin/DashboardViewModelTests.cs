using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.Api.Client;
using MZikmund.DataContracts.Stats;
using MZikmund.ViewModels.Admin;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels.Admin;

public class DashboardViewModelTests
{
	private static readonly DateOnly Today = new(2026, 12, 21);

	private readonly Mock<IMZikmundApi> _api = new();

	public DashboardViewModelTests() => TestLocalization.EnsureConfigured();

	// Late evening UTC; the range must still end on the UTC day.
	private DashboardViewModel CreateViewModel() =>
		new(_api.Object, NullLogger<DashboardViewModel>.Instance, new FixedTimeProvider(new(2026, 12, 21, 23, 30, 0, TimeSpan.Zero)));

	private static ApiResponse<T> Ok<T>(T content) => new(new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = new() }, content, new RefitSettings());

	private static SiteStatsDto Stats(
		DateOnly from,
		DateOnly to,
		long[]? dailyViews = null,
		TopPostDto[]? topPosts = null,
		PublishedMonthDto[]? calendar = null) => new()
		{
			From = from,
			To = to,
			Total = new(14, 8),
			Web = new(11, 6),
			App = new(3, 2),
			Daily = (dailyViews ?? [0]).Select((views, i) => new DailyViewsDto(from.AddDays(i), views, views / 2)).ToList(),
			TopPosts = topPosts ?? [],
			CommentCount = 5,
			PublishingCalendar = calendar ?? [],
		};

	private void SetupStats(SiteStatsDto stats) =>
		_api.Setup(a => a.GetSiteStatsAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>())).ReturnsAsync(Ok(stats));

	[Fact]
	public void Ranges_Are7_30And90Days_With30Selected()
	{
		var viewModel = CreateViewModel();

		Assert.Equal([7, 30, 90], viewModel.RangeOptions.Select(r => r.Days));
		Assert.Equal(1, viewModel.SelectedRangeIndex);
		Assert.Equal(30, viewModel.SelectedRange.Days);

		// RadioButtons shows the option itself.
		Assert.Equal(viewModel.RangeOptions[0].Label, viewModel.RangeOptions[0].ToString());
	}

	[Fact]
	public async Task Refresh_RequestsTheSelectedRangeEndingTodayUtc()
	{
		SetupStats(Stats(Today.AddDays(-29), Today));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		_api.Verify(a => a.GetSiteStatsAsync(Today.AddDays(-29), Today), Times.Once);
	}

	[Fact]
	public void ClearingTheSelection_KeepsTheRange()
	{
		var viewModel = CreateViewModel();

		viewModel.SelectedRangeIndex = -1;

		Assert.Equal(30, viewModel.SelectedRange.Days);
		_api.Verify(a => a.GetSiteStatsAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()), Times.Never);
	}

	[Fact]
	public void ChangingTheRange_ReloadsWithIt()
	{
		SetupStats(Stats(Today.AddDays(-6), Today));
		var viewModel = CreateViewModel();

		viewModel.SelectedRangeIndex = 0;

		_api.Verify(a => a.GetSiteStatsAsync(Today.AddDays(-6), Today), Times.Once);
	}

	[Fact]
	public async Task Refresh_FillsTotalsAndComments()
	{
		SetupStats(Stats(Today.AddDays(-29), Today));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal((14L, 8L), (viewModel.TotalViews, viewModel.TotalVisitors));
		Assert.Equal((11L, 6L), (viewModel.WebViews, viewModel.WebVisitors));
		Assert.Equal((3L, 2L), (viewModel.AppViews, viewModel.AppVisitors));
		Assert.Equal(5, viewModel.CommentCount);
		Assert.Equal((Today.AddDays(-29), Today), (viewModel.From, viewModel.To));
		Assert.True(viewModel.HasData);
		Assert.False(viewModel.HasError);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public async Task Refresh_ScalesDailyBarsToTheBusiestDay()
	{
		SetupStats(Stats(Today.AddDays(-2), Today, dailyViews: [5, 0, 20]));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal([Today.AddDays(-2), Today.AddDays(-1), Today], viewModel.DailyBars.Select(b => b.Date));
		Assert.Equal([0.25, 0, 1], viewModel.DailyBars.Select(b => b.Fraction));
		Assert.Equal(20, viewModel.DailyBars[2].Views);
	}

	[Fact]
	public async Task Refresh_WithNoViews_GivesFlatBars()
	{
		SetupStats(Stats(Today.AddDays(-1), Today, dailyViews: [0, 0]));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.All(viewModel.DailyBars, b => Assert.Equal(0, b.Fraction));
	}

	[Fact]
	public async Task Refresh_RanksTopPosts()
	{
		var first = Guid.NewGuid();
		SetupStats(Stats(Today, Today, topPosts:
		[
			new(first, "Popular", "popular", 40, 30),
			new(Guid.NewGuid(), "Quiet", "quiet", 10, 9),
		]));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal(
			[
				new DashboardTopPost(1, first, "Popular", "popular", 40, 30, 1),
				new DashboardTopPost(2, viewModel.TopPosts[1].PostId, "Quiet", "quiet", 10, 9, 0.25),
			],
			viewModel.TopPosts);
	}

	[Fact]
	public async Task Refresh_ScalesThePublishingCalendarToTheBusiestMonth()
	{
		SetupStats(Stats(Today, Today, calendar: [new(2026, 11, 2), new(2026, 12, 4), new(2027, 1, 0)]));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal(
			[new DashboardMonth(2026, 11, 2, 0.5), new DashboardMonth(2026, 12, 4, 1), new DashboardMonth(2027, 1, 0, 0)],
			viewModel.PublishingCalendar);
	}

	[Fact]
	public async Task Refresh_Failure_ShowsTheErrorState()
	{
		_api.Setup(a => a.GetSiteStatsAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>())).ThrowsAsync(new HttpRequestException("offline"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.HasData);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public async Task Refresh_UnsuccessfulResponse_ShowsTheErrorState()
	{
		_api.Setup(a => a.GetSiteStatsAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
			.ReturnsAsync(new ApiResponse<SiteStatsDto>(new HttpResponseMessage(HttpStatusCode.Forbidden) { RequestMessage = new() }, null, new RefitSettings()));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.HasData);
	}

	[Fact]
	public async Task Refresh_AfterAFailure_ClearsTheError()
	{
		_api.SetupSequence(a => a.GetSiteStatsAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>()))
			.ThrowsAsync(new HttpRequestException("offline"))
			.ReturnsAsync(Ok(Stats(Today, Today)));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);
		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.False(viewModel.HasError);
		Assert.True(viewModel.HasData);
	}

	[Fact]
	public async Task LateAnswerForAnOldRange_IsIgnored()
	{
		TaskCompletionSource<ApiResponse<SiteStatsDto>> slow = new();
		var old = Stats(Today.AddDays(-29), Today) with { CommentCount = 99 };
		_api.Setup(a => a.GetSiteStatsAsync(Today.AddDays(-29), Today)).Returns(slow.Task);
		_api.Setup(a => a.GetSiteStatsAsync(Today.AddDays(-6), Today)).ReturnsAsync(Ok(Stats(Today.AddDays(-6), Today)));
		var viewModel = CreateViewModel();

		var first = viewModel.RefreshCommand.ExecuteAsync(null);
		viewModel.SelectedRangeIndex = 0;
		slow.SetResult(Ok(old));
		await first;

		Assert.Equal(5, viewModel.CommentCount);
		Assert.False(viewModel.IsLoading);
	}

	private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
	{
		public override DateTimeOffset GetUtcNow() => now;
	}
}
