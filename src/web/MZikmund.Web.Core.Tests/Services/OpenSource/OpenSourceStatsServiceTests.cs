using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Content.OpenSource;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Core.Services.OpenSource;

namespace MZikmund.Web.Core.Tests.Services.OpenSource;

public class OpenSourceStatsServiceTests
{
	private const string StarsJson = """
		{
			"total_count": 2,
			"incomplete_results": false,
			"items": [
				{ "full_name": "unoplatform/uno", "stargazers_count": 12345 },
				{ "full_name": "MartinZikmund/WanaKana-net", "stargazers_count": 42 }
			]
		}
		""";

	private const string PullRequestsJson = """
		{ "total_count": 2000, "incomplete_results": false, "items": [] }
		""";

	private const string NuGetJson = """
		{
			"totalHits": 2,
			"data": [
				{ "id": "WanaKana-net", "totalDownloads": 100000 },
				{ "id": "MZikmund.Uno.RevenueCat", "totalDownloads": 5000 }
			]
		}
		""";

	private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

	private readonly FakeHandler _handler = new();
	private readonly MemoryCache _memoryCache = new(new MemoryCacheOptions());

	private OpenSourceStatsService CreateService(ICache? cache = null, string token = "")
	{
		Mock<IHttpClientFactory> factory = new();
		factory.Setup(f => f.CreateClient(OpenSourceStatsService.HttpClientName)).Returns(() => new HttpClient(_handler, disposeHandler: false));

		Mock<IDateProvider> dateProvider = new();
		dateProvider.Setup(d => d.UtcNow).Returns(Now);

		return new OpenSourceStatsService(
			factory.Object,
			cache ?? new Cache(_memoryCache),
			dateProvider.Object,
			Options.Create(new GitHubOptions { Token = token }),
			NullLogger<OpenSourceStatsService>.Instance);
	}

	private void RespondWithLiveData()
	{
		_handler.Respond("/search/repositories", HttpStatusCode.OK, StarsJson);
		_handler.Respond("/search/issues", HttpStatusCode.OK, PullRequestsJson);
		_handler.Respond("nuget.org", HttpStatusCode.OK, NuGetJson);
	}

	private static OpenSourceProject Project(string repository) =>
		OpenSourceCatalog.Projects.Single(project => project.Repository == repository);

	private static NuGetPackageRef Package(string id) =>
		OpenSourceCatalog.AllPackages.Single(package => package.Id == id);

	[Fact]
	public async Task GetStatsAsync_WhenAllSourcesAnswer_ParsesLiveNumbers()
	{
		RespondWithLiveData();
		var service = CreateService();

		var stats = await service.GetStatsAsync();

		Assert.True(stats.IsLive);
		Assert.Equal(Now, stats.UpdatedAt);
		Assert.Equal(12345, stats.StarsFor(OpenSourceCatalog.Uno));
		Assert.Equal(42, stats.StarsFor(Project("MartinZikmund/WanaKana-net")));
		Assert.Equal(2000, stats.UnoMergedPullRequests);
		Assert.Equal(100000, stats.DownloadsFor(Package("WanaKana-net")));
		Assert.Equal(5000, stats.DownloadsFor(Package("MZikmund.Uno.RevenueCat")));
	}

	[Fact]
	public async Task GetStatsAsync_RepositoryMissingFromResponse_KeepsCuratedStars()
	{
		RespondWithLiveData();
		var service = CreateService();

		var stats = await service.GetStatsAsync();

		var birdsky = Project("MartinZikmund/birdsky");
		Assert.Equal(birdsky.FallbackStars, stats.StarsFor(birdsky));
		var waniKani = Package("WaniKaniApi-net");
		Assert.Equal(waniKani.FallbackDownloads, stats.DownloadsFor(waniKani));
	}

	[Fact]
	public async Task GetStatsAsync_SearchesOnlyCuratedRepositoriesAndMergedUnoPullRequests()
	{
		RespondWithLiveData();
		var service = CreateService();

		await service.GetStatsAsync();

		var repoSearch = Uri.UnescapeDataString(_handler.Requests.Single(r => r.RequestUri!.AbsolutePath == "/search/repositories").RequestUri!.Query);
		Assert.Contains("repo:unoplatform/uno", repoSearch);
		Assert.Contains("repo:MartinZikmund/WanaKana-net", repoSearch);
		var prSearch = Uri.UnescapeDataString(_handler.Requests.Single(r => r.RequestUri!.AbsolutePath == "/search/issues").RequestUri!.Query);
		Assert.Contains("repo:unoplatform/uno author:MartinZikmund is:pr is:merged", prSearch);
		var nuget = _handler.Requests.Single(r => r.RequestUri!.Host.Contains("nuget.org"));
		Assert.Contains("owner%3Amzikmunddev", nuget.RequestUri!.Query);
	}

	[Fact]
	public async Task GetStatsAsync_SecondCall_IsServedFromCache()
	{
		RespondWithLiveData();
		var service = CreateService();

		var first = await service.GetStatsAsync();
		var second = await service.GetStatsAsync();

		Assert.Same(first, second);
		Assert.Equal(3, _handler.Requests.Count);
	}

	[Fact]
	public async Task GetStatsAsync_WhenLive_CachesForHours()
	{
		RespondWithLiveData();
		Mock<ICache> cache = new();
		var service = CreateService(cache.Object);

		await service.GetStatsAsync();

		cache.Verify(c => c.SetAsync(OpenSourceStatsService.CacheKey, It.IsAny<OpenSourceStats>(), TimeSpan.FromHours(6), It.IsAny<CancellationToken>()));
	}

	[Fact]
	public async Task GetStatsAsync_WhenEverythingFails_ReturnsCuratedNumbersAndRetriesSooner()
	{
		_handler.Respond("/search/repositories", HttpStatusCode.InternalServerError, "");
		_handler.Respond("/search/issues", HttpStatusCode.InternalServerError, "");
		_handler.Respond("nuget.org", HttpStatusCode.ServiceUnavailable, "");
		Mock<ICache> cache = new();
		var service = CreateService(cache.Object);

		var stats = await service.GetStatsAsync();

		Assert.False(stats.IsLive);
		Assert.Null(stats.UpdatedAt);
		Assert.Equal(OpenSourceCatalog.UnoMergedPullRequestsFallback, stats.UnoMergedPullRequests);
		Assert.Equal(OpenSourceCatalog.Uno.FallbackStars, stats.StarsFor(OpenSourceCatalog.Uno));
		Assert.Equal(OpenSourceStats.Fallback.TotalNuGetDownloads, stats.TotalNuGetDownloads);
		cache.Verify(c => c.SetAsync(OpenSourceStatsService.CacheKey, It.IsAny<OpenSourceStats>(), TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()));
	}

	[Fact]
	public async Task GetStatsAsync_WhenRateLimitedAfterSuccess_KeepsLastGoodValues()
	{
		RespondWithLiveData();
		var service = CreateService();
		await service.GetStatsAsync();
		_memoryCache.Remove(OpenSourceStatsService.CacheKey);
		_handler.Respond("/search/repositories", HttpStatusCode.Forbidden, """{ "message": "API rate limit exceeded" }""");
		_handler.Respond("/search/issues", HttpStatusCode.TooManyRequests, "");

		var stats = await service.GetStatsAsync();

		Assert.False(stats.IsLive);
		Assert.Equal(12345, stats.StarsFor(OpenSourceCatalog.Uno));
		Assert.Equal(2000, stats.UnoMergedPullRequests);
		Assert.Equal(100000, stats.DownloadsFor(Package("WanaKana-net")));
	}

	[Fact]
	public async Task GetStatsAsync_MalformedBody_FallsBackForThatSourceOnly()
	{
		RespondWithLiveData();
		_handler.Respond("/search/issues", HttpStatusCode.OK, "<html>not json</html>");
		_handler.Respond("nuget.org", HttpStatusCode.OK, """{ "unexpected": true }""");
		var service = CreateService();

		var stats = await service.GetStatsAsync();

		Assert.False(stats.IsLive);
		Assert.Equal(12345, stats.StarsFor(OpenSourceCatalog.Uno));
		Assert.Equal(OpenSourceCatalog.UnoMergedPullRequestsFallback, stats.UnoMergedPullRequests);
		Assert.Equal(Package("WanaKana-net").FallbackDownloads, stats.DownloadsFor(Package("WanaKana-net")));
		Assert.Equal(Now, stats.UpdatedAt);
	}

	[Fact]
	public async Task GetStatsAsync_WhenRequestTimesOut_ReturnsFallback()
	{
		_handler.Throw(new TaskCanceledException("timeout"));
		var service = CreateService();

		var stats = await service.GetStatsAsync();

		Assert.False(stats.IsLive);
		Assert.Equal(OpenSourceCatalog.Uno.FallbackStars, stats.StarsFor(OpenSourceCatalog.Uno));
	}

	[Fact]
	public async Task GetStatsAsync_WithToken_SendsItToGitHubOnly()
	{
		RespondWithLiveData();
		var service = CreateService(token: "secret-token");

		await service.GetStatsAsync();

		Assert.All(
			_handler.Requests.Where(r => r.RequestUri!.Host == "api.github.com"),
			r => Assert.Equal("Bearer secret-token", r.Headers.Authorization?.ToString()));
		Assert.Null(_handler.Requests.Single(r => r.RequestUri!.Host.Contains("nuget.org")).Headers.Authorization);
	}

	[Fact]
	public async Task GetStatsAsync_WithoutToken_SendsNoAuthorizationButAUserAgent()
	{
		RespondWithLiveData();
		var service = CreateService();

		await service.GetStatsAsync();

		Assert.All(
			_handler.Requests.Where(r => r.RequestUri!.Host == "api.github.com"),
			r =>
			{
				Assert.Null(r.Headers.Authorization);
				Assert.NotEmpty(r.Headers.UserAgent);
			});
	}

	[Fact]
	public void Fallback_CoversEveryCuratedRepositoryAndPackage()
	{
		var fallback = OpenSourceStats.Fallback;

		Assert.All(OpenSourceCatalog.AllRepositories, project => Assert.True(fallback.Stars.ContainsKey(project.Repository)));
		Assert.All(OpenSourceCatalog.AllPackages, package => Assert.True(fallback.NuGetDownloads.ContainsKey(package.Id)));
		Assert.False(fallback.IsLive);
	}

	private sealed class FakeHandler : HttpMessageHandler
	{
		private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _routes = new();
		private Exception? _exception;

		public List<HttpRequestMessage> Requests { get; } = new();

		public void Respond(string urlFragment, HttpStatusCode status, string body) => _routes[urlFragment] = (status, body);

		public void Throw(Exception exception) => _exception = exception;

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			Requests.Add(request);
			if (_exception is not null)
			{
				throw _exception;
			}

			var url = request.RequestUri!.ToString();
			var route = _routes.First(pair => url.Contains(pair.Key, StringComparison.Ordinal)).Value;
			return Task.FromResult(new HttpResponseMessage(route.Status)
			{
				Content = new StringContent(route.Body, Encoding.UTF8, "application/json"),
			});
		}
	}
}
