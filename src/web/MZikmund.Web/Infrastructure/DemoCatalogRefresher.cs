using MZikmund.Web.Core.Services.Demos;

namespace MZikmund.Web.Infrastructure;

/// <summary>
/// Loads the demo catalog at startup and keeps it fresh, so rendering a post never waits on the network.
/// </summary>
internal sealed class DemoCatalogRefresher(DemoCatalogProvider provider) : BackgroundService
{
	private static readonly TimeSpan StartupBudget = TimeSpan.FromSeconds(5);
	private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(1);

	public override async Task StartAsync(CancellationToken cancellationToken)
	{
		// Warm before the first request, but never hold startup hostage to the CDN.
		using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
		timeout.CancelAfter(StartupBudget);
		try
		{
			await provider.RefreshIfStaleAsync(timeout.Token);
		}
		catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
		{
		}

		await base.StartAsync(cancellationToken);
	}

	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		using PeriodicTimer timer = new(TickInterval);
		while (await timer.WaitForNextTickAsync(stoppingToken))
		{
			await provider.RefreshIfStaleAsync(stoppingToken);
		}
	}
}
