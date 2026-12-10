using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.Shared.Demos;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Core.Services.Demos;

namespace MZikmund.Web.Core.Tests.Services.Demos;

public class DemoCatalogProviderTests
{
	private const string ManifestJson = """
		[
			{ "name": "theming", "title": "Fluent controls and theming", "description": "Real WinUI controls.", "height": 460, "sourceUrl": "https://example.com/tree/abc/Demos/Theming" },
			{ "name": "easing", "title": "Easing function playground", "description": "Pick an easing function.", "height": 370 }
		]
		""";

	private readonly FakeHandler _handler = new();
	private readonly Mock<IDateProvider> _dates = new();
	private DateTimeOffset _now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

	public DemoCatalogProviderTests() => _dates.Setup(d => d.UtcNow).Returns(() => _now);

	private DemoCatalogProvider CreateProvider(string? baseUrl = "https://cdn.example.com/demos/abc123/")
	{
		DemoManifestClient client = new(new HttpClient(_handler), new DemoEmbedOptions { BaseUrl = baseUrl });
		return new(client, _dates.Object, NullLogger<DemoCatalogProvider>.Instance);
	}

	[Theory]
	[InlineData("https://cdn.example.com/demos/abc123/")]
	[InlineData("https://cdn.example.com/demos/abc123")]
	public async Task FetchesDemosJsonInsideTheBaseFolder(string baseUrl)
	{
		_handler.Respond(HttpStatusCode.OK, ManifestJson);
		var provider = CreateProvider(baseUrl);

		await provider.RefreshIfStaleAsync(CancellationToken.None);

		Assert.Equal(new Uri("https://cdn.example.com/demos/abc123/demos.json"), Assert.Single(_handler.Requests));
	}

	[Fact]
	public async Task ParsesTheManifest()
	{
		_handler.Respond(HttpStatusCode.OK, ManifestJson);
		var provider = CreateProvider();

		await provider.RefreshIfStaleAsync(CancellationToken.None);

		Assert.NotNull(provider.Current);
		Assert.Equal(2, provider.Current.All.Count);
		var theming = provider.Current.Find("theming")!;
		Assert.Equal(460, theming.Height);
		Assert.Equal("https://example.com/tree/abc/Demos/Theming", theming.SourceUrl);
	}

	[Fact]
	public void IsEmptyBeforeTheFirstRefresh()
	{
		var provider = CreateProvider();

		Assert.Null(provider.Current);
		Assert.Empty(_handler.Requests);
	}

	[Fact]
	public async Task CachesForAnHour()
	{
		_handler.Respond(HttpStatusCode.OK, ManifestJson);
		var provider = CreateProvider();

		await provider.RefreshIfStaleAsync(CancellationToken.None);
		_now += DemoCatalogProvider.CacheDuration - TimeSpan.FromSeconds(1);
		await provider.RefreshIfStaleAsync(CancellationToken.None);
		Assert.Single(_handler.Requests);

		_now += TimeSpan.FromSeconds(1);
		await provider.RefreshIfStaleAsync(CancellationToken.None);
		Assert.Equal(2, _handler.Requests.Count);
	}

	[Fact]
	public async Task NewManifestReplacesTheOldOne()
	{
		_handler.Respond(HttpStatusCode.OK, ManifestJson);
		var provider = CreateProvider();
		await provider.RefreshIfStaleAsync(CancellationToken.None);

		_handler.Respond(HttpStatusCode.OK, """[{ "name": "layout", "title": "Layout playground" }]""");
		_now += DemoCatalogProvider.CacheDuration;
		await provider.RefreshIfStaleAsync(CancellationToken.None);

		Assert.NotNull(provider.Current!.Find("layout"));
		Assert.Null(provider.Current.Find("theming"));
	}

	[Theory]
	[InlineData(HttpStatusCode.NotFound, "Not found")]
	[InlineData(HttpStatusCode.InternalServerError, "")]
	[InlineData(HttpStatusCode.OK, "<html>oops</html>")]
	public async Task FailedRefreshKeepsTheLastGoodCatalog(HttpStatusCode status, string body)
	{
		_handler.Respond(HttpStatusCode.OK, ManifestJson);
		var provider = CreateProvider();
		await provider.RefreshIfStaleAsync(CancellationToken.None);
		var good = provider.Current;

		_handler.Respond(status, body);
		_now += DemoCatalogProvider.CacheDuration;
		await provider.RefreshIfStaleAsync(CancellationToken.None);

		Assert.Equal(2, _handler.Requests.Count);
		Assert.Same(good, provider.Current);
	}

	[Fact]
	public async Task NetworkFailureWithoutPreviousCatalogLeavesItEmpty()
	{
		_handler.Throw(new HttpRequestException("No route to host"));
		var provider = CreateProvider();

		await provider.RefreshIfStaleAsync(CancellationToken.None);

		Assert.Null(provider.Current);
	}

	[Fact]
	public async Task TimeoutCountsAsAFailure()
	{
		_handler.Throw(new TaskCanceledException("HttpClient.Timeout"));
		var provider = CreateProvider();

		await provider.RefreshIfStaleAsync(CancellationToken.None);

		Assert.Null(provider.Current);
	}

	[Fact]
	public async Task FailureRetriesSoonerThanTheCacheDuration()
	{
		_handler.Respond(HttpStatusCode.ServiceUnavailable, "");
		var provider = CreateProvider();
		await provider.RefreshIfStaleAsync(CancellationToken.None);

		_now += DemoCatalogProvider.RetryInterval - TimeSpan.FromSeconds(1);
		await provider.RefreshIfStaleAsync(CancellationToken.None);
		Assert.Single(_handler.Requests);

		_handler.Respond(HttpStatusCode.OK, ManifestJson);
		_now += TimeSpan.FromSeconds(1);
		await provider.RefreshIfStaleAsync(CancellationToken.None);
		Assert.Equal(2, _handler.Requests.Count);
		Assert.NotNull(provider.Current);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("not a url")]
	[InlineData("ftp://cdn.example.com/demos/")]
	public async Task WithoutBaseUrlNothingIsFetched(string? baseUrl)
	{
		var provider = CreateProvider(baseUrl);

		await provider.RefreshIfStaleAsync(CancellationToken.None);

		Assert.Empty(_handler.Requests);
		Assert.Null(provider.Current);
	}

	[Fact]
	public async Task CallerCancellationPropagates()
	{
		_handler.Respond(HttpStatusCode.OK, ManifestJson);
		var provider = CreateProvider();
		using CancellationTokenSource cts = new();
		await cts.CancelAsync();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.RefreshIfStaleAsync(cts.Token));
		Assert.Null(provider.Current);
	}

	private sealed class FakeHandler : HttpMessageHandler
	{
		private Func<HttpResponseMessage> _respond = () => new HttpResponseMessage(HttpStatusCode.NotFound);

		public List<Uri> Requests { get; } = new();

		public void Respond(HttpStatusCode status, string body) =>
			_respond = () => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

		public void Throw(Exception exception) => _respond = () => throw exception;

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			cancellationToken.ThrowIfCancellationRequested();
			Requests.Add(request.RequestUri!);
			return Task.FromResult(_respond());
		}
	}
}
