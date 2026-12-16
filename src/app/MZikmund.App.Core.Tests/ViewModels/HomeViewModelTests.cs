using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.Api.Client;
using MZikmund.DataContracts;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.Videos;
using MZikmund.Services.Navigation;
using MZikmund.ViewModels;
using MZikmund.Web.Core.Services;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels;

public class HomeViewModelTests
{
	private readonly Mock<IMZikmundApi> _api = new();
	private readonly Mock<INavigationService> _navigation = new();

	public HomeViewModelTests()
	{
		TestLocalization.EnsureConfigured();
		_api.Setup(api => api.GetLatestVideosAsync(It.IsAny<int?>())).ReturnsAsync(Response(new List<VideoDto>()));
	}

	private HomeViewModel CreateViewModel()
	{
		Mock<IMarkdownConverter> markdownConverter = new();
		markdownConverter.Setup(converter => converter.ToPlainText(It.IsAny<string>())).Returns<string>(text => text);
		return new(_api.Object, markdownConverter.Object, _navigation.Object, NullLogger<HomeViewModel>.Instance);
	}

	private static ApiResponse<T> Response<T>(T? content, HttpStatusCode status = HttpStatusCode.OK) =>
		new(new HttpResponseMessage(status) { RequestMessage = new() }, content, new RefitSettings());

	private void SetupPosts(params string[] titles) =>
		_api.Setup(api => api.GetPostsAsync(1, It.IsAny<CancellationToken>()))
			.ReturnsAsync(Response(new PagedResponse<PostListItem>(
				titles.Select(title => new PostListItem { Title = title }),
				1,
				10,
				titles.Length)));

	private static VideoDto Video(string title, DateTimeOffset publishedDate) => new()
	{
		VideoId = title,
		Title = title,
		Description = "",
		ThumbnailUrl = "",
		PublishedDate = publishedDate,
		YouTubeUrl = "https://example.test/" + title,
	};

	[Fact]
	public async Task LoadPosts_NewestPostLeadsAndTheNextTwoFollow()
	{
		SetupPosts("First", "Second", "Third", "Fourth");
		var viewModel = CreateViewModel();

		await viewModel.LoadPostsCommand.ExecuteAsync(null);

		Assert.Equal("First", viewModel.LeadPost?.CardTitle);
		Assert.Equal(["Second", "Third"], viewModel.MorePosts.Select(post => post.CardTitle));
		Assert.True(viewModel.HasPosts);
		Assert.False(viewModel.HasPostsError);
	}

	[Fact]
	public async Task LoadPosts_SinglePostLeadsAlone()
	{
		SetupPosts("Only");
		var viewModel = CreateViewModel();

		await viewModel.LoadPostsCommand.ExecuteAsync(null);

		Assert.Equal("Only", viewModel.LeadPost?.CardTitle);
		Assert.Empty(viewModel.MorePosts);
	}

	[Fact]
	public async Task LoadPosts_NoPostsLeavesTheSectionEmpty()
	{
		SetupPosts();
		var viewModel = CreateViewModel();

		await viewModel.LoadPostsCommand.ExecuteAsync(null);

		Assert.Null(viewModel.LeadPost);
		Assert.False(viewModel.HasPosts);
	}

	[Fact]
	public async Task LoadPosts_FailedRequestReportsAnError()
	{
		_api.Setup(api => api.GetPostsAsync(1, It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException());
		var viewModel = CreateViewModel();

		await viewModel.LoadPostsCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasPostsError);
		Assert.False(viewModel.IsLoadingPosts);
	}

	[Fact]
	public void ViewNavigatedTo_NewestVideoLeadsAndTheRestFollow()
	{
		SetupPosts();
		_api.Setup(api => api.GetLatestVideosAsync(It.IsAny<int?>())).ReturnsAsync(Response(new List<VideoDto>
		{
			Video("Newest", DateTimeOffset.UtcNow),
			Video("Older", DateTimeOffset.UtcNow.AddDays(-60)),
		}));
		var viewModel = CreateViewModel();

		viewModel.ViewNavigatedTo(null);

		Assert.Equal("Newest", viewModel.LeadVideo?.CardTitle);
		Assert.Equal(["Older"], viewModel.MoreVideos.Select(video => video.CardTitle));
		Assert.True(viewModel.HasVideos);
	}

	[Fact]
	public void BrowseApps_OpensTheAppsSectionInTheApp()
	{
		var viewModel = CreateViewModel();

		viewModel.BrowseAppsCommand.Execute(null);

		_navigation.Verify(navigation => navigation.Navigate<AppsViewModel>(), Times.Once);
	}
}
