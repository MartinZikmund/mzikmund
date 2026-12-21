using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.DataContracts.Blog;
using MZikmund.Services.Account;
using MZikmund.Services.Dialogs;
using MZikmund.Services.Launching;
using MZikmund.Services.Navigation;
using MZikmund.ViewModels;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels;

public class PostViewModelTests
{
	private readonly Mock<IMZikmundApi> _api = new();
	private readonly Mock<ILauncherService> _launcher = new();
	private readonly Mock<INavigationService> _navigation = new();
	private readonly Mock<IUserService> _user = new();

	private PostViewModel CreateViewModel() =>
		new(_api.Object, Options.Create(new AppConfig { WebUrl = "https://example.test" }), CreateComments(), _launcher.Object, _navigation.Object, _user.Object, NullLogger<PostViewModel>.Instance);

	private CommentsViewModel CreateComments() =>
		new(
			_api.Object,
			Mock.Of<IUserService>(),
			Mock.Of<ISignInPrompt>(),
			Mock.Of<IDialogService>(),
			Mock.Of<IWindowShellProvider>(),
			NullLogger<CommentsViewModel>.Instance);

	private static ApiResponse<Post> PostResponse(Post? post, HttpStatusCode status = HttpStatusCode.OK) =>
		new(new HttpResponseMessage(status) { RequestMessage = new() }, post, new RefitSettings());

	[Theory]
	[InlineData(true, 200, false)]
	[InlineData(true, 0, false)]
	[InlineData(true, 404, true)]
	[InlineData(true, 500, true)]
	[InlineData(false, 200, true)]
	[InlineData(false, 0, true)]
	public void OnContentLoaded_TreatsHttpErrorsAsFailures(bool isSuccess, int httpStatusCode, bool expectedError)
	{
		var viewModel = CreateViewModel();

		viewModel.OnContentLoaded(isSuccess, httpStatusCode);

		Assert.Equal(expectedError, viewModel.HasError);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public void EmbedUrl_ForAReader_IsThePlainEmbedPage()
	{
		_api.Setup(a => a.GetPostAsync(It.IsAny<Guid>())).ReturnsAsync(PostResponse(new Post()));
		var postId = Guid.NewGuid();
		var viewModel = CreateViewModel();

		viewModel.ViewNavigatedTo(postId);

		Assert.Equal(new Uri($"https://example.test/embed/post/{postId}"), viewModel.EmbedUrl);
	}

	[Fact]
	public void EmbedUrl_ForTheAdmin_TurnsReadCountingOff()
	{
		_api.Setup(a => a.GetPostAsync(It.IsAny<Guid>())).ReturnsAsync(PostResponse(new Post()));
		_user.SetupGet(u => u.IsAdmin).Returns(true);
		var postId = Guid.NewGuid();
		var viewModel = CreateViewModel();

		viewModel.ViewNavigatedTo(postId);

		Assert.Equal(new Uri($"https://example.test/embed/post/{postId}?views=off"), viewModel.EmbedUrl);
		Assert.True(viewModel.HandleLink(new Uri(viewModel.EmbedUrl!, "?views=off#heading")));
	}

	[Fact]
	public void Retry_RequestsReload_BecauseTheEmbedUrlDoesNotChange()
	{
		_api.Setup(a => a.GetPostAsync(It.IsAny<Guid>())).ReturnsAsync(PostResponse(new Post()));
		var viewModel = CreateViewModel();
		viewModel.ViewNavigatedTo(Guid.NewGuid());
		viewModel.OnContentLoaded(isSuccess: false);

		var reloads = 0;
		viewModel.ReloadRequested += (_, _) => reloads++;

		viewModel.RetryCommand.Execute(null);

		Assert.Equal(1, reloads);
		Assert.True(viewModel.IsLoading);
		Assert.False(viewModel.HasError);
	}

	[Fact]
	public void Retry_ReloadsPostMetadata_WhenTheFirstLoadFailed()
	{
		Post loaded = new() { Title = "Loaded" };
		_api.SetupSequence(a => a.GetPostAsync(It.IsAny<Guid>()))
			.ThrowsAsync(new HttpRequestException("offline"))
			.ReturnsAsync(PostResponse(loaded));

		var viewModel = CreateViewModel();
		viewModel.ViewNavigatedTo(Guid.NewGuid());
		Assert.Null(viewModel.Post);

		viewModel.RetryCommand.Execute(null);

		Assert.Same(loaded, viewModel.Post);
	}

	[Fact]
	public void Retry_DoesNotRefetchPostMetadata_WhenItIsAlreadyLoaded()
	{
		_api.Setup(a => a.GetPostAsync(It.IsAny<Guid>())).ReturnsAsync(PostResponse(new Post()));
		var viewModel = CreateViewModel();
		viewModel.ViewNavigatedTo(Guid.NewGuid());

		viewModel.RetryCommand.Execute(null);

		_api.Verify(a => a.GetPostAsync(It.IsAny<Guid>()), Times.Once);
	}

	private PostViewModel CreateNavigatedViewModel()
	{
		_api.Setup(a => a.GetPostAsync(It.IsAny<Guid>())).ReturnsAsync(PostResponse(new Post()));
		var viewModel = CreateViewModel();
		viewModel.ViewNavigatedTo(Guid.NewGuid());
		return viewModel;
	}

	[Fact]
	public void HandleLink_AllowsTheEmbedAnchors()
	{
		var viewModel = CreateNavigatedViewModel();

		Assert.True(viewModel.HandleLink(new Uri(viewModel.EmbedUrl!, "#heading")));

		_launcher.Verify(l => l.LaunchAsync(It.IsAny<Uri>()), Times.Never);
	}

	[Fact]
	public void HandleLink_CancelsAndOpensExternalLinksInTheBrowser()
	{
		var viewModel = CreateNavigatedViewModel();
		Uri external = new("https://github.com/MartinZikmund");

		Assert.False(viewModel.HandleLink(external));

		_launcher.Verify(l => l.LaunchAsync(external), Times.Once);
	}

	[Fact]
	public void HandleLink_CancelsAndOpensCategoryLinksInTheBrowser()
	{
		var viewModel = CreateNavigatedViewModel();
		Uri category = new("https://example.test/blog/categories/uno");

		Assert.False(viewModel.HandleLink(category));

		_launcher.Verify(l => l.LaunchAsync(category), Times.Once);
	}

	[Fact]
	public async Task OpenPostAsync_NavigatesToTheResolvedPost()
	{
		var id = Guid.NewGuid();
		_api.Setup(a => a.GetPostByRouteNameAsync("other-post")).ReturnsAsync(PostResponse(new Post { Id = id }));
		var viewModel = CreateNavigatedViewModel();

		await viewModel.OpenPostAsync("other-post", new Uri("https://example.test/blog/other-post"));

		_navigation.Verify(n => n.Navigate<PostViewModel>(id), Times.Once);
		_launcher.Verify(l => l.LaunchAsync(It.IsAny<Uri>()), Times.Never);
	}

	[Theory]
	[InlineData(HttpStatusCode.NotFound)]
	[InlineData(HttpStatusCode.InternalServerError)]
	public async Task OpenPostAsync_FallsBackToTheBrowser_WhenThePostCannotBeResolved(HttpStatusCode status)
	{
		_api.Setup(a => a.GetPostByRouteNameAsync("gone")).ReturnsAsync(PostResponse(null, status));
		var viewModel = CreateNavigatedViewModel();
		Uri link = new("https://example.test/blog/gone");

		await viewModel.OpenPostAsync("gone", link);

		_launcher.Verify(l => l.LaunchAsync(link), Times.Once);
		_navigation.Verify(n => n.Navigate<PostViewModel>(It.IsAny<object>()), Times.Never);
	}
}
