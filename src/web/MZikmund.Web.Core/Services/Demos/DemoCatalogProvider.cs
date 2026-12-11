using System.Text.Json;
using Microsoft.Extensions.Logging;
using MZikmund.Shared.Demos;

namespace MZikmund.Web.Core.Services.Demos;

/// <summary>
/// Holds the last good <c>demos.json</c> for the synchronous Markdown renderer. A background refresher calls
/// <see cref="RefreshIfStaleAsync"/>; a failed refresh keeps the previous catalog and retries sooner.
/// </summary>
public sealed class DemoCatalogProvider(DemoManifestClient client, IDateProvider dateProvider, ILogger<DemoCatalogProvider> logger)
	: IDemoCatalogProvider, IDisposable
{
	public static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
	public static readonly TimeSpan RetryInterval = TimeSpan.FromMinutes(1);

	private readonly SemaphoreSlim _gate = new(1, 1);
	private DateTimeOffset _nextRefresh = DateTimeOffset.MinValue;
	private volatile DemoCatalog? _current;

	public DemoCatalog? Current => _current;

	public async Task RefreshIfStaleAsync(CancellationToken cancellationToken)
	{
		if (client.ManifestUri is null || dateProvider.UtcNow < _nextRefresh)
		{
			return;
		}

		await _gate.WaitAsync(cancellationToken);
		try
		{
			if (dateProvider.UtcNow < _nextRefresh)
			{
				return;
			}

			try
			{
				_current = await client.GetCatalogAsync(cancellationToken);
				_nextRefresh = dateProvider.UtcNow + CacheDuration;
			}
			catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
			{
				_nextRefresh = dateProvider.UtcNow + RetryInterval;
				logger.LogWarning(ex, "Couldn't load the demo catalog from {ManifestUri}; keeping the previous one.", client.ManifestUri);
			}
		}
		finally
		{
			_gate.Release();
		}
	}

	public void Dispose() => _gate.Dispose();
}
