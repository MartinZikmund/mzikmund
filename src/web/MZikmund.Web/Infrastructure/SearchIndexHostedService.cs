using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Infrastructure;

/// <summary>
/// Builds the search index in the background at startup, then again whenever content changes.
/// </summary>
public sealed class SearchIndexHostedService : BackgroundService
{
	// Catches what no command announces: another instance's writes, or a direct database edit.
	private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);
	private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

	private readonly SearchIndexStore _store;
	private readonly ILogger<SearchIndexHostedService> _logger;

	public SearchIndexHostedService(SearchIndexStore store, ILogger<SearchIndexHostedService> logger)
	{
		_store = store;
		_logger = logger;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			var delay = RefreshInterval;
			try
			{
				await _store.RebuildAsync(stoppingToken);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				_logger.LogError(ex, "Building the search index failed; retrying in {Delay}.", RetryDelay);
				_store.GiveUpOnFirstBuild();
				delay = RetryDelay;
			}

			try
			{
				await _store.WaitForRebuildRequestAsync(delay, stoppingToken);
			}
			catch (OperationCanceledException)
			{
				return;
			}
		}
	}
}
