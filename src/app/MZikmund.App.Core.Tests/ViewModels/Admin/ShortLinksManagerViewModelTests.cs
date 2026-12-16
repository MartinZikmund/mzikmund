using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.Api.Client;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Models.Dialogs;
using MZikmund.Services.Clipboard;
using MZikmund.Services.Dialogs;
using MZikmund.Services.Loading;
using MZikmund.ViewModels.Admin;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels.Admin;

public class ShortLinksManagerViewModelTests
{
	private readonly Mock<IMZikmundApi> _api = new();
	private readonly Mock<IDialogService> _dialogs = new();
	private readonly Mock<IClipboardService> _clipboard = new();

	public ShortLinksManagerViewModelTests() => TestLocalization.EnsureConfigured();

	private ShortLinksManagerViewModel CreateViewModel() =>
		new(_api.Object, _dialogs.Object, Mock.Of<ILoadingIndicator>(), _clipboard.Object, NullLogger<ShortLinksManagerViewModel>.Instance);

	private static ApiResponse<T> Ok<T>(T content) => new(new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = new() }, content, new RefitSettings());

	private static async Task<ApiResponse<T>> ProblemAsync<T>(HttpStatusCode status, string detail)
	{
		HttpResponseMessage response = new(status)
		{
			RequestMessage = new(),
			Content = new StringContent($$"""{"status":{{(int)status}},"detail":"{{detail}}"}""", System.Text.Encoding.UTF8, "application/problem+json"),
		};
		var error = await ApiException.Create(new HttpRequestMessage(), HttpMethod.Post, response, new RefitSettings());
		return new(response, default, new RefitSettings(), error);
	}

	private static ShortLink Link(string slug, string? target = "https://example.com", string? postTitle = null) => new()
	{
		Id = Guid.NewGuid(),
		Slug = slug,
		TargetUrl = postTitle is null ? target : null,
		PostId = postTitle is null ? null : Guid.NewGuid(),
		PostTitle = postTitle,
		ShortUrl = $"https://mzik.dev/{slug}",
	};

	private void SetupLinks(params ShortLink[] links) =>
		_api.Setup(a => a.GetShortLinksAsync()).ReturnsAsync(Ok(links));

	private void DialogReturns(ContentDialogResult result, Action<AddOrUpdateShortLinkDialogViewModel>? fill = null) =>
		_dialogs
			.Setup(d => d.ShowAsync(It.IsAny<AddOrUpdateShortLinkDialogViewModel>()))
			.Callback<AddOrUpdateShortLinkDialogViewModel>(dialog => fill?.Invoke(dialog))
			.ReturnsAsync(result);

	[Fact]
	public async Task Refresh_ListsLinksInServerOrder()
	{
		SetupLinks(Link("new"), Link("old"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal(["new", "old"], viewModel.Links.Select(l => l.Slug));
		Assert.True(viewModel.HasItems);
		Assert.False(viewModel.HasError);
	}

	[Fact]
	public async Task Refresh_Failure_ShowsTheErrorState()
	{
		_api.Setup(a => a.GetShortLinksAsync()).ThrowsAsync(new HttpRequestException("offline"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.IsLoading);
		Assert.Empty(viewModel.Links);
	}

	[Theory]
	[InlineData("ndc", "ndc")]
	[InlineData("GITHUB", "uno")]
	[InlineData("hello", "p1")]
	public async Task SearchText_FiltersBySlugTargetAndPostTitle(string search, string expectedSlug)
	{
		SetupLinks(Link("ndc", "https://ndcoslo.com"), Link("uno", "https://github.com/unoplatform/uno"), Link("p1", postTitle: "Hello world"));
		var viewModel = CreateViewModel();
		await viewModel.RefreshCommand.ExecuteAsync(null);

		viewModel.SearchText = search;

		Assert.Equal(expectedSlug, Assert.Single(viewModel.Links).Slug);
	}

	[Fact]
	public async Task Add_SendsWhatTheDialogCollected()
	{
		SetupLinks();
		DialogReturns(ContentDialogResult.Primary, dialog =>
		{
			dialog.Slug = "ndc";
			dialog.TargetUrl = "https://ndcoslo.com";
			dialog.IsPermanent = true;
		});
		ShortLink? sent = null;
		_api.Setup(a => a.AddShortLinkAsync(It.IsAny<ShortLink>()))
			.Callback<ShortLink>(link => sent = link)
			.ReturnsAsync(Ok(Link("ndc")));
		var viewModel = CreateViewModel();

		await viewModel.AddLinkCommand.ExecuteAsync(null);

		Assert.NotNull(sent);
		Assert.Equal("ndc", sent.Slug);
		Assert.Equal("https://ndcoslo.com", sent.TargetUrl);
		Assert.True(sent.IsPermanent);
		_api.Verify(a => a.GetShortLinksAsync(), Times.Once);
	}

	[Fact]
	public async Task Add_Cancelled_SendsNothing()
	{
		DialogReturns(ContentDialogResult.None);
		var viewModel = CreateViewModel();

		await viewModel.AddLinkCommand.ExecuteAsync(null);

		_api.Verify(a => a.AddShortLinkAsync(It.IsAny<ShortLink>()), Times.Never);
	}

	[Fact]
	public async Task Add_TakenSlug_ShowsTheServersReason()
	{
		SetupLinks();
		DialogReturns(ContentDialogResult.Primary, dialog =>
		{
			dialog.Slug = "ndc";
			dialog.TargetUrl = "https://ndcoslo.com";
		});
		_api.Setup(a => a.AddShortLinkAsync(It.IsAny<ShortLink>()))
			.Returns(() => ProblemAsync<ShortLink>(HttpStatusCode.Conflict, "The slug 'ndc' is already taken."));
		var viewModel = CreateViewModel();

		await viewModel.AddLinkCommand.ExecuteAsync(null);

		_dialogs.Verify(d => d.ShowStatusMessageAsync(StatusMessageDialogType.Error, It.IsAny<string>(), "The slug 'ndc' is already taken."));
	}

	[Fact]
	public async Task Edit_Save_UpdatesTheLink()
	{
		var link = Link("ndc");
		SetupLinks(link);
		DialogReturns(ContentDialogResult.Primary, dialog => dialog.Slug = "ndc-oslo");
		_api.Setup(a => a.UpdateShortLinkAsync(link.Id, It.IsAny<ShortLink>())).ReturnsAsync(Ok(link));
		var viewModel = CreateViewModel();

		await viewModel.EditLinkCommand.ExecuteAsync(link);

		_api.Verify(a => a.UpdateShortLinkAsync(link.Id, It.Is<ShortLink>(l => l.Slug == "ndc-oslo" && l.TargetUrl == link.TargetUrl)));
	}

	[Fact]
	public async Task Edit_Delete_DeletesTheLink()
	{
		var link = Link("ndc");
		SetupLinks();
		DialogReturns(ContentDialogResult.Secondary);
		_api.Setup(a => a.DeleteShortLinkAsync(link.Id)).ReturnsAsync(Mock.Of<IApiResponse>(r => r.IsSuccessStatusCode));
		var viewModel = CreateViewModel();

		await viewModel.EditLinkCommand.ExecuteAsync(link);

		_api.Verify(a => a.DeleteShortLinkAsync(link.Id), Times.Once);
	}

	[Fact]
	public void Copy_PutsTheShortUrlOnTheClipboard()
	{
		var viewModel = CreateViewModel();

		viewModel.CopyLinkCommand.Execute(Link("ndc"));

		_clipboard.Verify(c => c.CopyText("https://mzik.dev/ndc"));
	}
}
