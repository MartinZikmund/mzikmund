using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Core.Features.Stats;

/// <summary>
/// Flushes buffered view counts every <see cref="DefaultInterval"/>, and once more on shutdown.
/// A crash loses at most one interval of counts. Each tick also drops yesterday's visitor hashes.
/// </summary>
public sealed class PostViewFlushService : BackgroundService
{
	public static readonly TimeSpan DefaultInterval = TimeSpan.FromSeconds(45);

	private readonly PostViewFlusher _flusher;
	private readonly UniqueVisitorTracker _visitors;
	private readonly IDateProvider _dateProvider;
	private readonly ILogger<PostViewFlushService> _logger;
	private readonly TimeSpan _interval;

	public PostViewFlushService(
		PostViewFlusher flusher,
		UniqueVisitorTracker visitors,
		IDateProvider dateProvider,
		ILogger<PostViewFlushService> logger,
		TimeSpan? interval = null)
	{
		_flusher = flusher;
		_visitors = visitors;
		_dateProvider = dateProvider;
		_logger = logger;
		_interval = interval ?? DefaultInterval;
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using PeriodicTimer timer = new(_interval);
		try
		{
			while (await timer.WaitForNextTickAsync(stoppingToken))
			{
				_visitors.Expire(DateOnly.FromDateTime(_dateProvider.UtcNow.UtcDateTime));

				// Not cancelled by shutdown: a half-finished flush would be counted twice.
				await FlushAsync(CancellationToken.None);
			}
		}
		catch (OperationCanceledException)
		{
		}
	}

	public override async Task StopAsync(CancellationToken cancellationToken)
	{
		await base.StopAsync(cancellationToken);
		await FlushAsync(cancellationToken);
	}

	private async Task FlushAsync(CancellationToken cancellationToken)
	{
		try
		{
			await _flusher.FlushAsync(cancellationToken);
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Writing post view counts failed; they stay buffered for the next attempt.");
		}
	}
}
