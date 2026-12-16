using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.DataContracts.Blog;
using MZikmund.Models.Dialogs;
using MZikmund.Services.Clipboard;
using MZikmund.Services.Dialogs;
using MZikmund.Services.Loading;
using MZikmund.Services.Navigation;
using MZikmund.Services.Timers;
using MZikmund.Shared.Extensions;
using MZikmund.ViewModels.Admin;
using MZikmund.Web.Core.Services;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels;

public class PostEditorViewModelTests
{
	private readonly Mock<IMZikmundApi> _api = new();
	private readonly Mock<IClipboardService> _clipboard = new();
	private readonly Mock<IDialogService> _dialogs = new();

	public PostEditorViewModelTests() => TestLocalization.EnsureConfigured();

	private PostEditorViewModel CreateViewModel() =>
		new(
			_api.Object,
			Mock.Of<IWindowShellProvider>(),
			_dialogs.Object,
			Mock.Of<ILoadingIndicator>(),
			Mock.Of<IPostContentProcessor>(),
			Mock.Of<ITimerFactory>(),
			_clipboard.Object,
			Options.Create(new AppConfig { WebUrl = "https://example.test" }),
			NullLogger<PostEditorViewModel>.Instance,
			NullLogger<MediaBrowserDialogViewModel>.Instance);

	private static ApiResponse<T> Ok<T>(T content) =>
		new(new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = new() }, content, new RefitSettings());

	private static ApiResponse<T> Failed<T>() where T : class =>
		new(new HttpResponseMessage(HttpStatusCode.InternalServerError) { RequestMessage = new() }, null, new RefitSettings());

	private PostEditorViewModel OpenPost(PostAdmin post)
	{
		_api.Setup(a => a.GetPostForAdminAsync(post.Id)).ReturnsAsync(Ok(post));
		var viewModel = CreateViewModel();
		viewModel.ViewNavigatedTo(post.Id);
		return viewModel;
	}

	private static PostAdmin Draft() => new() { Id = Guid.NewGuid(), Title = "Draft", RouteName = "draft" };

	private static PostAdmin Live() => new() { Id = Guid.NewGuid(), Title = "Live", RouteName = "live", IsPublished = true, PublishedDate = DateTimeOffset.UtcNow.AddDays(-1) };

	private static PostAdmin Scheduled() => new() { Id = Guid.NewGuid(), Title = "Scheduled", RouteName = "scheduled", IsPublished = true, PublishedDate = DateTimeOffset.UtcNow.AddDays(3) };

	private PostEditorViewModel NewPost()
	{
		var viewModel = CreateViewModel();
		viewModel.ViewNavigatedTo(null);
		viewModel.PostTitle = "Fresh";
		return viewModel;
	}

	[Fact]
	public async Task NewPost_WithoutAShortLink_IsNotSaved()
	{
		var viewModel = NewPost();

		await viewModel.SaveCommand.ExecuteAsync(null);

		_api.Verify(a => a.AddPostAsync(It.IsAny<Post>()), Times.Never);
		_dialogs.Verify(d => d.ShowStatusMessageAsync(StatusMessageDialogType.Error, It.IsAny<string>(), "ShortLinkRequired"));
	}

	[Theory]
	[InlineData("bad slug")]
	[InlineData("-uno")]
	public async Task InvalidShortLink_IsNotSaved(string slug)
	{
		var viewModel = NewPost();
		viewModel.ShortLinkSlug = slug;

		await viewModel.SaveCommand.ExecuteAsync(null);

		_api.Verify(a => a.AddPostAsync(It.IsAny<Post>()), Times.Never);
		_dialogs.Verify(d => d.ShowStatusMessageAsync(StatusMessageDialogType.Error, It.IsAny<string>(), "ShortLinkInvalid"));
	}

	[Fact]
	public async Task NewPost_SendsTheNormalizedShortLink_AndCanCopyItOnceSaved()
	{
		var id = Guid.NewGuid();
		Post? sent = null;
		_api.Setup(a => a.AddPostAsync(It.IsAny<Post>()))
			.Callback((Post body) => sent = body)
			.ReturnsAsync(Ok<Post>(new() { Id = id, ShortLinkSlug = "uno7", ShortLinkUrl = "https://mzik.dev/uno7" }));
		_api.Setup(a => a.GetPostForAdminAsync(id)).ReturnsAsync(Ok(new PostAdmin { Id = id, RouteName = "fresh" }));
		var viewModel = NewPost();
		viewModel.ShortLinkSlug = " Uno7 ";
		Assert.False(viewModel.CopyShortLinkCommand.CanExecute(null));

		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.Equal("uno7", sent!.ShortLinkSlug);
		Assert.Equal("uno7", viewModel.ShortLinkSlug);
		Assert.True(viewModel.CopyShortLinkCommand.CanExecute(null));

		viewModel.CopyShortLinkCommand.Execute(null);

		_clipboard.Verify(c => c.CopyText("https://mzik.dev/uno7"));
	}

	[Fact]
	public async Task ExistingPost_MaySaveWithoutAShortLink()
	{
		var post = Draft();
		var viewModel = OpenPost(post);
		Post? sent = null;
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>()))
			.Callback((Guid _, Post body) => sent = body)
			.ReturnsAsync(Ok<Post>(new() { Id = post.Id }));

		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.NotNull(sent);
		Assert.Null(sent.ShortLinkSlug);
	}

	[Fact]
	public void ExistingPost_ShowsItsShortLinkAndCanCopyIt()
	{
		var post = Live();
		post.ShortLinkSlug = "uno7";
		post.ShortLinkUrl = "https://mzik.dev/uno7";

		var viewModel = OpenPost(post);

		Assert.Equal("uno7", viewModel.ShortLinkSlug);
		Assert.False(viewModel.IsDirty);
		Assert.True(viewModel.CopyShortLinkCommand.CanExecute(null));
	}

	[Fact]
	public void EditingTheShortLink_MarksThePostDirty()
	{
		var viewModel = OpenPost(Draft());

		viewModel.ShortLinkSlug = "uno7";

		Assert.True(viewModel.IsDirty);
	}

	[Fact]
	public async Task TakenShortLink_ShowsTheServersReason()
	{
		HttpResponseMessage response = new(HttpStatusCode.Conflict)
		{
			RequestMessage = new(),
			Content = new StringContent("""{"status":409,"detail":"The slug 'uno7' is already taken."}""", System.Text.Encoding.UTF8, "application/problem+json"),
		};
		var error = await ApiException.Create(new HttpRequestMessage(), HttpMethod.Post, response, new RefitSettings());
		_api.Setup(a => a.AddPostAsync(It.IsAny<Post>())).ReturnsAsync(new ApiResponse<Post>(response, null, new RefitSettings(), error));
		var viewModel = NewPost();
		viewModel.ShortLinkSlug = "uno7";

		await viewModel.SaveCommand.ExecuteAsync(null);

		_dialogs.Verify(d => d.ShowStatusMessageAsync(StatusMessageDialogType.Error, It.IsAny<string>(), "The slug 'uno7' is already taken."));
	}

	[Fact]
	public void ScheduledPost_CountsDownInsteadOfClaimingToBeLive()
	{
		var viewModel = OpenPost(Scheduled());

		Assert.True(viewModel.IsScheduled);
		Assert.False(viewModel.IsLive);
		Assert.False(viewModel.CanChangePublished);
		Assert.StartsWith("Goes live in", viewModel.ScheduledCountdown);
	}

	[Fact]
	public void LivePost_IsNotScheduled()
	{
		var viewModel = OpenPost(Live());

		Assert.False(viewModel.IsScheduled);
		Assert.True(viewModel.IsLive);
		Assert.Equal("", viewModel.ScheduledCountdown);
	}

	[Fact]
	public void ScheduledPost_BecomesLiveWhenItsDatePasses()
	{
		var post = Scheduled();
		var viewModel = OpenPost(post);

		viewModel.UpdateSchedule(post.PublishedDate!.Value.AddSeconds(1));

		Assert.False(viewModel.IsScheduled);
		Assert.True(viewModel.IsLive);
		Assert.Equal("", viewModel.ScheduledCountdown);
	}

	[Fact]
	public async Task SchedulingADraft_StartsTheCountdownOnceTheServerConfirms()
	{
		var post = Draft();
		var goesLive = DateTimeOffset.UtcNow.AddDays(3);
		var viewModel = OpenPost(post);
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>())).ReturnsAsync(Ok<Post>(new() { Id = post.Id, IsPublished = true, PublishedDate = goesLive }));
		_api.Setup(a => a.GetPostForAdminAsync(post.Id)).ReturnsAsync(Ok(new PostAdmin { Id = post.Id, RouteName = post.RouteName, IsPublished = true, PublishedDate = goesLive }));

		viewModel.IsPublished = true;
		Assert.False(viewModel.IsScheduled);

		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.True(viewModel.IsScheduled);
		Assert.False(viewModel.IsLive);
	}

	[Fact]
	public async Task FailedSave_DoesNotStartACountdown()
	{
		var post = Draft();
		var viewModel = OpenPost(post);
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>())).ReturnsAsync(Failed<Post>());

		viewModel.IsPublished = true;
		viewModel.PublishDateValue = DateTimeOffset.Now.AddDays(3);
		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.False(viewModel.IsScheduled);
	}

	[Fact]
	public async Task Save_SendsTheOffsetOfThePickedDateRatherThanToday()
	{
		var post = Draft();
		var viewModel = OpenPost(post);
		Post? sent = null;
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>()))
			.Callback((Guid _, Post body) => sent = body)
			.ReturnsAsync(Ok<Post>(new() { Id = post.Id }));

		// Half a year out lands on the other side of the clock change in zones that have one.
		var picked = DateTime.Today.AddMonths(6);
		viewModel.PublishDateValue = new DateTimeOffset(picked);
		viewModel.PublishTime = new TimeSpan(9, 0, 0);
		await viewModel.SaveCommand.ExecuteAsync(null);

		var local = picked.AddHours(9);
		Assert.Equal(new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local)), sent!.PublishedDate);
	}

	[Fact]
	public void LivePost_LocksThePublishedToggle() =>
		Assert.False(OpenPost(Live()).CanChangePublished);

	[Fact]
	public void Draft_KeepsThePublishedToggleUnlocked() =>
		Assert.True(OpenPost(Draft()).CanChangePublished);

	[Fact]
	public async Task PublishingADraft_LocksTheToggleOnceTheServerConfirms()
	{
		var post = Draft();
		var viewModel = OpenPost(post);
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>())).ReturnsAsync(Ok<Post>(new() { Id = post.Id, IsPublished = true }));
		_api.Setup(a => a.GetPostForAdminAsync(post.Id)).ReturnsAsync(Ok(new PostAdmin { Id = post.Id, RouteName = post.RouteName, IsPublished = true }));

		viewModel.IsPublished = true;
		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.False(viewModel.CanChangePublished);
		Assert.False(viewModel.IsDirty);
	}

	[Fact]
	public async Task FailedSave_LeavesTheToggleUnlocked()
	{
		var post = Draft();
		var viewModel = OpenPost(post);
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>())).ReturnsAsync(Failed<Post>());

		viewModel.IsPublished = true;
		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.True(viewModel.CanChangePublished);
		Assert.True(viewModel.IsDirty);
	}

	[Fact]
	public async Task Save_ShowsThePublishedStateTheServerKept()
	{
		var post = Draft();
		var viewModel = OpenPost(post);
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>())).ReturnsAsync(Ok<Post>(new() { Id = post.Id }));
		_api.Setup(a => a.GetPostForAdminAsync(post.Id)).ReturnsAsync(Ok(new PostAdmin { Id = post.Id, RouteName = post.RouteName, IsPublished = false }));

		viewModel.IsPublished = true;
		await viewModel.SaveCommand.ExecuteAsync(null);

		Assert.False(viewModel.IsPublished);
		Assert.False(viewModel.IsDirty);
	}

	[Fact]
	public async Task FailedPublish_LetsTheRouteKeepFollowingTheTitle()
	{
		var post = Draft();
		var viewModel = OpenPost(post);
		_api.Setup(a => a.UpdatePostAsync(post.Id, It.IsAny<Post>())).ReturnsAsync(Failed<Post>());

		viewModel.IsPublished = true;
		await viewModel.SaveCommand.ExecuteAsync(null);

		viewModel.PostTitle = "Renamed";

		Assert.Equal("Renamed".GenerateRouteName(), viewModel.PostRouteName);
	}
}
