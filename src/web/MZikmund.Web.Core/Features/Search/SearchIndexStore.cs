using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MZikmund.Web.Data;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// Holds the current <see cref="SearchIndex"/>. Readers take the reference and keep using that
/// snapshot; a rebuild swaps in a new one without ever blocking them.
/// </summary>
public sealed class SearchIndexStore : ISearchIndexProvider
{
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly SearchStaticContent _staticContent;
	private readonly ILogger<SearchIndexStore> _logger;
	private readonly TaskCompletionSource<SearchIndex> _firstBuild = new(TaskCreationOptions.RunContinuationsAsynchronously);
	private readonly SemaphoreSlim _rebuildRequested = new(0, 1);
	private volatile SearchIndex? _current;

	public SearchIndexStore(
		IServiceScopeFactory scopeFactory,
		SearchStaticContent staticContent,
		ILogger<SearchIndexStore> logger)
	{
		_scopeFactory = scopeFactory;
		_staticContent = staticContent;
		_logger = logger;
	}

	public ValueTask<SearchIndex> GetAsync(CancellationToken cancellationToken = default) =>
		_current is { } current ? new(current) : new(_firstBuild.Task.WaitAsync(cancellationToken));

	public void RequestRebuild()
	{
		lock (_rebuildRequested)
		{
			if (_rebuildRequested.CurrentCount == 0)
			{
				_rebuildRequested.Release();
			}
		}
	}

	/// <summary>
	/// Completes with <c>true</c> when a rebuild was requested, or <c>false</c> after <paramref name="timeout"/>.
	/// </summary>
	public Task<bool> WaitForRebuildRequestAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
		_rebuildRequested.WaitAsync(timeout, cancellationToken);

	public async Task RebuildAsync(CancellationToken cancellationToken = default)
	{
		var started = Stopwatch.GetTimestamp();

		await using var scope = _scopeFactory.CreateAsyncScope();
		var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
		var index = await SearchIndexBuilder.BuildAsync(dbContext, _staticContent, cancellationToken);

		_current = index;
		_firstBuild.TrySetResult(index);

		_logger.LogInformation(
			"Search index built in {Elapsed:F0} ms: {Documents} documents, {Terms} terms.",
			Stopwatch.GetElapsedTime(started).TotalMilliseconds,
			index.DocumentCount,
			index.TermCount);
	}

	/// <summary>
	/// Lets searches return nothing rather than wait on a first build that failed.
	/// </summary>
	public void GiveUpOnFirstBuild() => _firstBuild.TrySetResult(SearchIndex.Empty);
}
