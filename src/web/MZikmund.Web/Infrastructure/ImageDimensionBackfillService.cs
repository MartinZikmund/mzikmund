using MZikmund.Web.Core.Features.Blobs;

namespace MZikmund.Web.Infrastructure;

/// <summary>
/// After startup, fills in stored dimensions for image blobs that don't have them yet, in small batches.
/// Re-checks periodically so images added by the blob sync get picked up too.
/// </summary>
internal sealed class ImageDimensionBackfillService(IServiceScopeFactory scopeFactory, ILogger<ImageDimensionBackfillService> logger) : BackgroundService
{
	private const int BatchSize = 20;
	private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(30);
	private static readonly TimeSpan BatchPause = TimeSpan.FromSeconds(1);
	private static readonly TimeSpan RecheckInterval = TimeSpan.FromHours(6);

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		try
		{
			await Task.Delay(StartupDelay, stoppingToken);
			while (!stoppingToken.IsCancellationRequested)
			{
				await RunUntilDoneAsync(stoppingToken);
				await Task.Delay(RecheckInterval, stoppingToken);
			}
		}
		catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
		{
		}
	}

	private async Task RunUntilDoneAsync(CancellationToken cancellationToken)
	{
		HashSet<Guid> skipped = new();
		var total = 0;
		try
		{
			while (true)
			{
				using var scope = scopeFactory.CreateScope();
				var backfiller = scope.ServiceProvider.GetRequiredService<ImageDimensionBackfiller>();
				var filled = await backfiller.RunBatchAsync(BatchSize, skipped, cancellationToken);
				total += filled;

				// An empty batch is done; a batch that only failed means storage is likely down, so stop.
				if (filled == 0)
				{
					break;
				}

				await Task.Delay(BatchPause, cancellationToken);
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "Image dimension backfill failed, will retry later");
		}

		var skippedCount = skipped.Count;
		if ((total > 0 || skippedCount > 0) && logger.IsEnabled(LogLevel.Information))
		{
			logger.LogInformation("Image dimension backfill filled {Filled} images, skipped {Skipped}", total, skippedCount);
		}
	}
}
