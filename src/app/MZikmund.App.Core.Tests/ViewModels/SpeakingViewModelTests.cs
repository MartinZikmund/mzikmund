using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.Api.Client;
using MZikmund.DataContracts.Speaking;
using MZikmund.Services.Launching;
using MZikmund.ViewModels;
using MZikmund.ViewModels.Items;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels;

public class SpeakingViewModelTests
{
	private readonly Mock<IMZikmundApi> _api = new();
	private readonly Mock<ILauncherService> _launcher = new();

	public SpeakingViewModelTests() => TestLocalization.EnsureConfigured();

	private SpeakingViewModel CreateViewModel() => new(_api.Object, _launcher.Object, NullLogger<SpeakingViewModel>.Instance);

	private static ApiResponse<T> Response<T>(T? content, HttpStatusCode status = HttpStatusCode.OK) =>
		new(new HttpResponseMessage(status) { RequestMessage = new() }, content, new RefitSettings());

	private static TalkDto Talk(string title, DateOnly date, params string[] topics) => new()
	{
		Title = title,
		DisplayTitle = title,
		Event = title + " Conf",
		Location = "Prague, Czechia",
		Date = date,
		Topics = topics,
	};

	private void SetupSpeaking(SpeakingDto speaking) =>
		_api.Setup(api => api.GetSpeakingAsync()).ReturnsAsync(Response(speaking));

	private static SpeakingDto Sample() => new()
	{
		Upcoming = [Talk("Next", new(2027, 2, 1), "Uno Platform")],
		PastByYear =
		[
			new(2025, [Talk("Late", new(2025, 9, 1), "C#"), Talk("Early", new(2025, 2, 1), "Uno Platform")]),
			new(2024, [Talk("Old", new(2024, 5, 1), "C#")]),
		],
		Topics = [new("C#", "csharp", 2), new("Uno Platform", "uno-platform", 2)],
		Sessions = [new("Workshop", "Hands on", true, ["XAML"])],
	};

	[Fact]
	public async Task Refresh_ShowsUpcomingPastAndSessions()
	{
		SetupSpeaking(Sample());
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal(["Next"], viewModel.Upcoming.Select(talk => talk.Title));
		Assert.Equal([2025, 2024], viewModel.PastByYear.Select(year => year.Year));
		Assert.Equal(["Late", "Early"], viewModel.PastByYear[0].Talks.Select(talk => talk.Title));
		Assert.Equal("Workshop", Assert.Single(viewModel.Sessions).Title);
		Assert.True(viewModel.HasContent);
		Assert.False(viewModel.IsEmpty);
	}

	[Fact]
	public async Task Refresh_OffersAnAllFilterFirstAndSelectsIt()
	{
		SetupSpeaking(Sample());
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal([null, "csharp", "uno-platform"], viewModel.Topics.Select(topic => topic.Slug));
		Assert.Equal(4, viewModel.Topics[0].Count);
		Assert.Same(viewModel.Topics[0], viewModel.SelectedTopic);
		Assert.True(viewModel.HasTopics);
	}

	[Fact]
	public async Task SelectTopic_KeepsOnlyMatchingTalksAndDropsEmptyYears()
	{
		SetupSpeaking(Sample());
		var viewModel = CreateViewModel();
		await viewModel.RefreshCommand.ExecuteAsync(null);

		viewModel.SelectTopic(viewModel.Topics.Single(topic => topic.Slug == "uno-platform"));

		Assert.Equal(["Next"], viewModel.Upcoming.Select(talk => talk.Title));
		Assert.Equal([2025], viewModel.PastByYear.Select(year => year.Year));
		Assert.Equal(["Early"], viewModel.PastByYear[0].Talks.Select(talk => talk.Title));
		Assert.Equal([false, false, true], viewModel.Topics.Select(topic => topic.IsSelected));
	}

	[Fact]
	public async Task SelectTopic_NoUpcomingMatch_HidesTheUpcomingSection()
	{
		SetupSpeaking(Sample());
		var viewModel = CreateViewModel();
		await viewModel.RefreshCommand.ExecuteAsync(null);

		viewModel.SelectTopic(viewModel.Topics.Single(topic => topic.Slug == "csharp"));

		Assert.False(viewModel.HasUpcoming);
		Assert.True(viewModel.HasPast);
	}

	[Fact]
	public async Task SelectTopic_AllAgain_RestoresEveryTalk()
	{
		SetupSpeaking(Sample());
		var viewModel = CreateViewModel();
		await viewModel.RefreshCommand.ExecuteAsync(null);
		viewModel.SelectTopic(viewModel.Topics[1]);

		viewModel.SelectTopic(viewModel.Topics[0]);

		Assert.Equal(3, viewModel.PastByYear.Sum(year => year.Talks.Count));
		Assert.True(viewModel.HasUpcoming);
	}

	[Fact]
	public async Task Refresh_AgainKeepsTheSelectedTopic()
	{
		SetupSpeaking(Sample());
		var viewModel = CreateViewModel();
		await viewModel.RefreshCommand.ExecuteAsync(null);
		viewModel.SelectTopic(viewModel.Topics[1]);

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal("csharp", viewModel.SelectedTopic?.Slug);
		Assert.False(viewModel.HasUpcoming);
	}

	[Fact]
	public async Task Refresh_NoTalks_IsEmpty()
	{
		SetupSpeaking(new() { Upcoming = [], PastByYear = [], Topics = [], Sessions = [] });
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.IsEmpty);
		Assert.False(viewModel.HasContent);
		Assert.False(viewModel.HasTopics);
	}

	[Fact]
	public async Task Refresh_Failure_ShowsTheError()
	{
		_api.Setup(api => api.GetSpeakingAsync()).ReturnsAsync(Response<SpeakingDto>(null, HttpStatusCode.InternalServerError));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.IsEmpty);
		Assert.False(viewModel.HasContent);
	}

	[Fact]
	public async Task Refresh_Exception_ShowsTheError()
	{
		_api.Setup(api => api.GetSpeakingAsync()).ThrowsAsync(new HttpRequestException("offline"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public void TalkItem_ApproximateDate_ShowsOnlyTheMonth()
	{
		TalkItemViewModel talk = new(Talk("T", new(2025, 2, 1)) with { DateIsApproximate = true });

		Assert.Equal("Feb 2025", talk.DateText);
		Assert.Equal("Feb 2025 · Prague, Czechia", talk.Meta);
	}

	[Fact]
	public void TalkItem_ExactDate_ShowsTheDay()
	{
		TalkItemViewModel talk = new(Talk("T", new(2025, 8, 26)));

		Assert.Equal("Aug 26, 2025", talk.DateText);
	}

	[Fact]
	public void TalkItem_UnknownSession_DoesNotRepeatTheEvent()
	{
		TalkItemViewModel talk = new(Talk("T", new(2025, 8, 26)) with { Title = null, DisplayTitle = "NDC Oslo", Event = "NDC Oslo" });

		Assert.Equal("NDC Oslo", talk.Title);
		Assert.False(talk.HasEvent);
	}

	[Fact]
	public void TalkItem_KeepsOnlyValidLinks()
	{
		TalkItemViewModel talk = new(Talk("T", new(2025, 8, 26)) with { RecordingUrl = "https://example.test/v", SlidesUrl = "nope" });

		Assert.True(talk.HasRecording);
		Assert.False(talk.HasSlides);
		Assert.True(talk.HasLinks);
	}

	[Fact]
	public async Task OpenLink_LaunchesTheUri()
	{
		var viewModel = CreateViewModel();
		Uri uri = new("https://example.test/v");

		await viewModel.OpenLinkCommand.ExecuteAsync(uri);

		_launcher.Verify(launcher => launcher.LaunchAsync(uri), Times.Once);
	}
}
