using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.DataContracts.Search;
using MZikmund.Services.Launching;
using MZikmund.Services.Navigation;
using MZikmund.ViewModels;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels;

public class SearchViewModelTests
{
	private readonly Mock<IMZikmundApi> _api = new();
	private readonly Mock<INavigationService> _navigation = new();
	private readonly Mock<ILauncherService> _launcher = new();

	public SearchViewModelTests() => TestLocalization.EnsureConfigured();

	private SearchViewModel CreateViewModel() => new(
		_api.Object,
		_navigation.Object,
		_launcher.Object,
		Options.Create(new AppConfig { WebUrl = "https://example.test/" }),
		NullLogger<SearchViewModel>.Instance);

	private static ApiResponse<T> Response<T>(T? content, HttpStatusCode status = HttpStatusCode.OK) =>
		new(new HttpResponseMessage(status) { RequestMessage = new() }, content, new RefitSettings());

	private static SearchResultItem Post(string title, Guid? id = null) => new()
	{
		Kind = SearchResultKind.Post,
		Id = id ?? Guid.NewGuid(),
		Title = title,
		TitleSegments = [new(title, false)],
		Url = "/blog/" + title.ToLowerInvariant(),
		PublishedDate = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero),
		Category = "Uno Platform",
		CategoryUrl = "/blog/categories/uno-platform",
		Excerpt = [new("About ", false), new("uno", true)],
	};

	private static SearchResultItem App(string title) => new()
	{
		Kind = SearchResultKind.App,
		Title = title,
		TitleSegments = [new(title, false)],
		Url = "/apps/" + title.ToLowerInvariant(),
		Excerpt = [],
	};

	private static SearchTopic Topic(string name, SearchTopicKind kind = SearchTopicKind.Tag) => new()
	{
		Kind = kind,
		DisplayName = name,
		RouteName = name.ToLowerInvariant(),
		Url = "/blog/tags/" + name.ToLowerInvariant(),
		PostCount = 3,
	};

	private void SetupSearch(string query, SearchResponse response) =>
		_api.Setup(api => api.SearchAsync(query, SearchViewModel.ResultLimit, null)).ReturnsAsync(Response(response));

	private static SearchResponse Results(string query, IReadOnlyList<SearchResultItem> results, IReadOnlyList<SearchTopic>? topics = null) => new()
	{
		Query = query,
		TotalCount = results.Count,
		Results = results,
		Topics = topics ?? [],
	};

	[Fact]
	public void BeforeSearching_IsIdle()
	{
		var viewModel = CreateViewModel();

		Assert.True(viewModel.IsIdle);
		Assert.False(viewModel.IsEmpty);
		Assert.False(viewModel.HasResults);
	}

	[Fact]
	public async Task Search_GroupsPostsAppsAndTopics()
	{
		SetupSearch("uno", Results("uno", [Post("First"), App("Stopwatch"), Post("Second")], [Topic("Uno")]));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";

		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.Equal(["First", "Second"], viewModel.Posts.Select(post => post.Title));
		Assert.Equal(["Stopwatch"], viewModel.Apps.Select(app => app.Title));
		Assert.Equal(["Uno"], viewModel.Topics.Select(topic => topic.DisplayName));
		Assert.True(viewModel.HasPosts);
		Assert.True(viewModel.HasApps);
		Assert.True(viewModel.HasTopics);
		Assert.True(viewModel.HasResults);
		Assert.False(viewModel.IsIdle);
		Assert.False(viewModel.IsEmpty);
		Assert.False(viewModel.HasError);
	}

	[Fact]
	public async Task Search_TrimsTheQuery()
	{
		SetupSearch("uno", Results("uno", [Post("First")]));
		var viewModel = CreateViewModel();
		viewModel.Query = "  uno ";

		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.Single(viewModel.Posts);
	}

	[Fact]
	public async Task Search_ReportsTheResultCount()
	{
		SetupSearch("uno", Results("uno", [Post("First"), Post("Second")]) with { TotalCount = 2 });
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";

		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.Equal("2 results for “uno”", viewModel.StatusText);
	}

	[Fact]
	public async Task Search_NothingFound_IsEmpty()
	{
		SetupSearch("zzz", Results("zzz", []));
		var viewModel = CreateViewModel();
		viewModel.Query = "zzz";

		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.True(viewModel.IsEmpty);
		Assert.False(viewModel.HasResults);
		Assert.False(viewModel.IsIdle);
	}

	[Fact]
	public async Task Search_TopicsOnly_IsNotEmpty()
	{
		SetupSearch("uno", Results("uno", [], [Topic("Uno")]));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";

		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.False(viewModel.IsEmpty);
		Assert.True(viewModel.HasTopics);
	}

	[Fact]
	public async Task Search_BlankQuery_ClearsResultsWithoutCallingTheApi()
	{
		SetupSearch("uno", Results("uno", [Post("First")]));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";
		await viewModel.SearchCommand.ExecuteAsync(null);

		viewModel.Query = "   ";
		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.Empty(viewModel.Posts);
		Assert.True(viewModel.IsIdle);
		_api.Verify(api => api.SearchAsync(It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<int?>()), Times.Once);
	}

	[Fact]
	public async Task Search_FailedResponse_ShowsTheErrorAndDropsOldResults()
	{
		SetupSearch("uno", Results("uno", [Post("First")]));
		_api.Setup(api => api.SearchAsync("boom", It.IsAny<int?>(), It.IsAny<int?>()))
			.ReturnsAsync(Response<SearchResponse>(null, HttpStatusCode.InternalServerError));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";
		await viewModel.SearchCommand.ExecuteAsync(null);

		viewModel.Query = "boom";
		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.Empty(viewModel.Posts);
		Assert.False(viewModel.IsEmpty);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public async Task Search_Exception_ShowsTheError()
	{
		_api.Setup(api => api.SearchAsync("uno", It.IsAny<int?>(), It.IsAny<int?>())).ThrowsAsync(new HttpRequestException("offline"));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";

		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public async Task Search_AnOlderResponseArrivingLate_IsIgnored()
	{
		TaskCompletionSource<ApiResponse<SearchResponse>> slow = new();
		_api.Setup(api => api.SearchAsync("un", It.IsAny<int?>(), It.IsAny<int?>())).Returns(slow.Task);
		SetupSearch("uno", Results("uno", [Post("Newest")]));
		var viewModel = CreateViewModel();

		viewModel.Query = "un";
		var first = viewModel.SearchCommand.ExecuteAsync(null);
		viewModel.Query = "uno";
		await viewModel.SearchCommand.ExecuteAsync(null);
		slow.SetResult(Response(Results("un", [Post("Stale")])));
		await first;

		Assert.Equal(["Newest"], viewModel.Posts.Select(post => post.Title));
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public void NavigatedTo_WithAQuery_SearchesForIt()
	{
		SetupSearch("uno", Results("uno", [Post("First")]));
		var viewModel = CreateViewModel();

		viewModel.ViewNavigatedTo("uno");

		Assert.Equal("uno", viewModel.Query);
		_api.Verify(api => api.SearchAsync("uno", SearchViewModel.ResultLimit, null), Times.Once);
	}

	[Fact]
	public async Task OpenResult_Post_OpensItInTheApp()
	{
		var id = Guid.NewGuid();
		SetupSearch("uno", Results("uno", [Post("First", id)]));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";
		await viewModel.SearchCommand.ExecuteAsync(null);

		await viewModel.OpenResultAsync(viewModel.Posts[0]);

		_navigation.Verify(navigation => navigation.Navigate<PostViewModel>(id), Times.Once);
		_launcher.Verify(launcher => launcher.LaunchAsync(It.IsAny<Uri>()), Times.Never);
	}

	[Fact]
	public async Task OpenResult_App_OpensItsPageOnTheWebsite()
	{
		SetupSearch("stop", Results("stop", [App("Stopwatch")]));
		var viewModel = CreateViewModel();
		viewModel.Query = "stop";
		await viewModel.SearchCommand.ExecuteAsync(null);

		await viewModel.OpenResultAsync(viewModel.Apps[0]);

		_launcher.Verify(launcher => launcher.LaunchAsync(new Uri("https://example.test/apps/stopwatch")), Times.Once);
	}

	[Fact]
	public async Task OpenTopic_OpensItsPostListOnTheWebsite()
	{
		SetupSearch("uno", Results("uno", [], [Topic("Uno")]));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";
		await viewModel.SearchCommand.ExecuteAsync(null);

		await viewModel.OpenTopicAsync(viewModel.Topics[0]);

		_launcher.Verify(launcher => launcher.LaunchAsync(new Uri("https://example.test/blog/tags/uno")), Times.Once);
	}

	[Fact]
	public async Task ResultItem_JoinsTheDateAndCategory()
	{
		SetupSearch("uno", Results("uno", [Post("First")]));
		var viewModel = CreateViewModel();
		viewModel.Query = "uno";
		await viewModel.SearchCommand.ExecuteAsync(null);

		Assert.Equal("Dec 1, 2026 · Uno Platform", viewModel.Posts[0].Meta);
		Assert.True(viewModel.Posts[0].HasExcerpt);
	}
}
