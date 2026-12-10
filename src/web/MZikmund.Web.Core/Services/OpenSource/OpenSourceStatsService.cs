using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Content.OpenSource;

namespace MZikmund.Web.Core.Services.OpenSource;

/// <summary>
/// Live GitHub and NuGet numbers for /open-source. One refresh costs two GitHub search calls
/// and one NuGet call, so the unauthenticated limits are never close. A failed source keeps its
/// last good values, or the curated ones from <see cref="OpenSourceCatalog"/>.
/// </summary>
public sealed class OpenSourceStatsService : IOpenSourceStatsService
{
	public const string HttpClientName = "OpenSourceStats";

	internal const string CacheKey = "open-source-stats";

	internal static readonly TimeSpan FreshFor = TimeSpan.FromHours(6);

	// Short enough to recover soon, long enough not to hammer a rate-limited API.
	internal static readonly TimeSpan RetryAfterFailure = TimeSpan.FromMinutes(30);

	private const string GitHubApi = "https://api.github.com";

	private const string NuGetSearch = "https://azuresearch-usnc.nuget.org/query";

	private readonly IHttpClientFactory _httpClientFactory;
	private readonly ICache _cache;
	private readonly IDateProvider _dateProvider;
	private readonly GitHubOptions _gitHubOptions;
	private readonly ILogger<OpenSourceStatsService> _logger;
	private readonly SemaphoreSlim _refreshLock = new(1, 1);

	private readonly Dictionary<string, int> _stars = OpenSourceStats.FallbackStars();
	private readonly Dictionary<string, long> _downloads = OpenSourceStats.FallbackDownloads();
	private int _mergedPullRequests = OpenSourceCatalog.UnoMergedPullRequestsFallback;
	private DateTimeOffset? _updatedAt;

	public OpenSourceStatsService(
		IHttpClientFactory httpClientFactory,
		ICache cache,
		IDateProvider dateProvider,
		IOptions<GitHubOptions> gitHubOptions,
		ILogger<OpenSourceStatsService> logger)
	{
		_httpClientFactory = httpClientFactory;
		_cache = cache;
		_dateProvider = dateProvider;
		_gitHubOptions = gitHubOptions.Value;
		_logger = logger;
	}

	public async Task<OpenSourceStats> GetStatsAsync(CancellationToken cancellationToken = default)
	{
		var cached = await _cache.GetAsync<OpenSourceStats>(CacheKey, cancellationToken);
		if (cached is not null)
		{
			return cached;
		}

		await _refreshLock.WaitAsync(cancellationToken);
		try
		{
			cached = await _cache.GetAsync<OpenSourceStats>(CacheKey, cancellationToken);
			if (cached is not null)
			{
				return cached;
			}

			var stats = await RefreshAsync(cancellationToken);
			await _cache.SetAsync(CacheKey, stats, stats.IsLive ? FreshFor : RetryAfterFailure, cancellationToken);
			return stats;
		}
		finally
		{
			_refreshLock.Release();
		}
	}

	private async Task<OpenSourceStats> RefreshAsync(CancellationToken cancellationToken)
	{
		var starsTask = TryFetchAsync("GitHub stars", FetchStarsAsync, cancellationToken);
		var pullRequestsTask = TryFetchAsync("merged pull requests", FetchMergedPullRequestsAsync, cancellationToken);
		var downloadsTask = TryFetchAsync("NuGet downloads", FetchDownloadsAsync, cancellationToken);
		await Task.WhenAll(starsTask, pullRequestsTask, downloadsTask);

		var stars = await starsTask;
		var pullRequests = await pullRequestsTask;
		var downloads = await downloadsTask;

		if (stars is not null)
		{
			foreach (var (repository, count) in stars)
			{
				_stars[repository] = count;
			}
		}

		if (pullRequests is int mergedCount)
		{
			_mergedPullRequests = mergedCount;
		}

		if (downloads is not null)
		{
			foreach (var (id, count) in downloads)
			{
				_downloads[id] = count;
			}
		}

		if (stars is not null || pullRequests is not null || downloads is not null)
		{
			_updatedAt = _dateProvider.UtcNow;
		}

		return new OpenSourceStats(
			new Dictionary<string, int>(_stars, StringComparer.OrdinalIgnoreCase),
			_mergedPullRequests,
			new Dictionary<string, long>(_downloads, StringComparer.OrdinalIgnoreCase),
			stars is not null && pullRequests is not null && downloads is not null,
			_updatedAt);
	}

	private async Task<T?> TryFetchAsync<T>(string source, Func<CancellationToken, Task<T>> fetch, CancellationToken cancellationToken)
	{
		try
		{
			return await fetch(cancellationToken);
		}
		catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException or KeyNotFoundException
			|| (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
		{
			_logger.LogWarning(ex, "Could not refresh {Source}; keeping the last known values.", source);
			return default;
		}
	}

	private async Task<Dictionary<string, int>> FetchStarsAsync(CancellationToken cancellationToken)
	{
		// One search covers every curated repository: repo qualifiers are ORed.
		var query = string.Join(' ', OpenSourceCatalog.AllRepositories.Select(project => "repo:" + project.Repository));
		using var document = await GetGitHubAsync($"/search/repositories?q={Uri.EscapeDataString(query)}&per_page=100", cancellationToken);
		return ParseStars(document);
	}

	private async Task<int?> FetchMergedPullRequestsAsync(CancellationToken cancellationToken)
	{
		var query = $"repo:{OpenSourceCatalog.Uno.Repository} author:{OpenSourceCatalog.GitHubUser} is:pr is:merged";
		using var document = await GetGitHubAsync($"/search/issues?q={Uri.EscapeDataString(query)}&per_page=1", cancellationToken);
		return ParseTotalCount(document);
	}

	private async Task<Dictionary<string, long>> FetchDownloadsAsync(CancellationToken cancellationToken)
	{
		var client = _httpClientFactory.CreateClient(HttpClientName);
		var url = $"{NuGetSearch}?q={Uri.EscapeDataString("owner:" + OpenSourceCatalog.NuGetOwner)}&take=100&prerelease=true&semVerLevel=2.0.0";
		using var response = await client.GetAsync(url, cancellationToken);
		response.EnsureSuccessStatusCode();
		await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
		using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
		return ParseDownloads(document);
	}

	private async Task<JsonDocument> GetGitHubAsync(string pathAndQuery, CancellationToken cancellationToken)
	{
		var client = _httpClientFactory.CreateClient(HttpClientName);
		using var request = new HttpRequestMessage(HttpMethod.Get, GitHubApi + pathAndQuery);
		// GitHub rejects requests without a User-Agent.
		request.Headers.UserAgent.ParseAdd("mzikmund.dev");
		request.Headers.Accept.ParseAdd("application/vnd.github+json");
		request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
		if (!string.IsNullOrWhiteSpace(_gitHubOptions.Token))
		{
			request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _gitHubOptions.Token);
		}

		using var response = await client.SendAsync(request, cancellationToken);
		response.EnsureSuccessStatusCode();
		await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
		return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
	}

	internal static Dictionary<string, int> ParseStars(JsonDocument document)
	{
		Dictionary<string, int> stars = new(StringComparer.OrdinalIgnoreCase);
		foreach (var item in document.RootElement.GetProperty("items").EnumerateArray())
		{
			stars[item.GetProperty("full_name").GetString()!] = item.GetProperty("stargazers_count").GetInt32();
		}

		return stars;
	}

	internal static int ParseTotalCount(JsonDocument document) =>
		document.RootElement.GetProperty("total_count").GetInt32();

	internal static Dictionary<string, long> ParseDownloads(JsonDocument document)
	{
		Dictionary<string, long> downloads = new(StringComparer.OrdinalIgnoreCase);
		foreach (var item in document.RootElement.GetProperty("data").EnumerateArray())
		{
			downloads[item.GetProperty("id").GetString()!] = item.GetProperty("totalDownloads").GetInt64();
		}

		return downloads;
	}
}
