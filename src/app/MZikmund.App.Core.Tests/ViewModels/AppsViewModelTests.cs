using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.DataContracts.Apps;
using MZikmund.Services.Launching;
using MZikmund.ViewModels;
using Refit;

namespace MZikmund.App.Core.Tests.ViewModels;

public class AppsViewModelTests
{
	private readonly Mock<IMZikmundApi> _api = new();
	private readonly Mock<ILauncherService> _launcher = new();

	public AppsViewModelTests() => TestLocalization.EnsureConfigured();

	private AppsViewModel CreateViewModel() => new(
		_api.Object,
		_launcher.Object,
		Options.Create(new AppConfig { WebUrl = "https://example.test" }),
		NullLogger<AppsViewModel>.Instance);

	private static ApiResponse<T> Response<T>(T? content, HttpStatusCode status = HttpStatusCode.OK) =>
		new(new HttpResponseMessage(status) { RequestMessage = new() }, content, new RefitSettings());

	private static AppDto App(string name, string? iconUrl = "/apps/x/icon.png", string? liveDemoUrl = null) => new()
	{
		Slug = name.Replace(" ", "", StringComparison.Ordinal),
		Name = name,
		Tagline = "Tagline of " + name,
		AccentColor = "#8a3d9c",
		IconUrl = iconUrl,
		PageUrl = "/Apps/" + name.Replace(" ", "", StringComparison.Ordinal),
		Platforms = ["Windows", "Android"],
		StoreLinks = [new(AppStoreKind.Microsoft, "https://apps.microsoft.com/detail/x"), new(AppStoreKind.GooglePlay, "not a url")],
		LiveDemoUrl = liveDemoUrl,
	};

	private void SetupApps(params AppDto[] apps) =>
		_api.Setup(api => api.GetAppsAsync()).ReturnsAsync(Response(apps.ToList()));

	[Fact]
	public async Task Refresh_ListsTheAppsInOrder()
	{
		SetupApps(App("Daily Plants"), App("Fluent Stopwatch"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.Equal(["Daily Plants", "Fluent Stopwatch"], viewModel.Apps.Select(app => app.Name));
		Assert.False(viewModel.IsEmpty);
		Assert.False(viewModel.HasError);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public async Task Refresh_ResolvesSiteRelativeUrlsAgainstTheWebsite()
	{
		SetupApps(App("Fluent Stopwatch", liveDemoUrl: "https://fluentstopwatch.uno"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		var app = viewModel.Apps.Single();
		Assert.Equal(new Uri("https://example.test/apps/x/icon.png"), app.IconUri);
		Assert.Equal(new Uri("https://example.test/Apps/FluentStopwatch"), app.PageUri);
		Assert.True(app.HasLiveDemo);
		Assert.Equal("Windows · Android", app.Platforms);
		Assert.Equal("F", app.Monogram);
	}

	[Fact]
	public async Task Refresh_DropsStoreLinksThatAreNotUrls()
	{
		SetupApps(App("Daily Plants"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		var link = Assert.Single(viewModel.Apps.Single().StoreLinks);
		Assert.Equal(AppStoreKind.Microsoft, link.Store);
	}

	[Fact]
	public async Task Refresh_AppWithoutIcon_FallsBackToTheMonogram()
	{
		SetupApps(App("Plain", iconUrl: null));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.False(viewModel.Apps.Single().HasIcon);
		Assert.False(viewModel.Apps.Single().HasLiveDemo);
	}

	[Fact]
	public async Task Refresh_NoApps_IsEmpty()
	{
		SetupApps();
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.IsEmpty);
	}

	[Fact]
	public async Task Refresh_FailedResponse_ShowsTheError()
	{
		_api.Setup(api => api.GetAppsAsync()).ReturnsAsync(Response<List<AppDto>>(null, HttpStatusCode.ServiceUnavailable));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.IsEmpty);
	}

	[Fact]
	public async Task Refresh_Exception_ShowsTheError()
	{
		_api.Setup(api => api.GetAppsAsync()).ThrowsAsync(new HttpRequestException("offline"));
		var viewModel = CreateViewModel();

		await viewModel.RefreshCommand.ExecuteAsync(null);

		Assert.True(viewModel.HasError);
		Assert.False(viewModel.IsLoading);
	}

	[Fact]
	public async Task OpenLink_LaunchesTheUri()
	{
		var viewModel = CreateViewModel();
		Uri uri = new("https://fluentstopwatch.uno");

		await viewModel.OpenLinkCommand.ExecuteAsync(uri);

		_launcher.Verify(launcher => launcher.LaunchAsync(uri), Times.Once);
	}
}
