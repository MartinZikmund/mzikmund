using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.Stats;

/// <summary>
/// Writes buffered view counts to <see cref="PostViewDailyEntity"/> rows, adding to rows that exist.
/// </summary>
public sealed class PostViewFlusher
{
	private readonly PostViewBuffer _buffer;
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly ILogger<PostViewFlusher> _logger;

	public PostViewFlusher(PostViewBuffer buffer, IServiceScopeFactory scopeFactory, ILogger<PostViewFlusher> logger)
	{
		_buffer = buffer;
		_scopeFactory = scopeFactory;
		_logger = logger;
	}

	/// <summary>
	/// Flushes the buffer. On a database failure whatever was not written goes back into the buffer
	/// for the next attempt, and the exception is rethrown.
	/// </summary>
	public async Task FlushAsync(CancellationToken cancellationToken)
	{
		var pending = _buffer.Drain().ToList();
		if (pending.Count == 0)
		{
			return;
		}

		var written = 0;
		try
		{
			using var scope = _scopeFactory.CreateScope();
			var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
			for (; written < pending.Count; written++)
			{
				await UpsertAsync(db, pending[written].Key, pending[written].Value, cancellationToken);
			}
		}
		catch
		{
			foreach (var (key, counts) in pending.Skip(written))
			{
				_buffer.Add(key, counts);
			}

			throw;
		}
	}

	private async Task UpsertAsync(DatabaseContext db, PostViewKey key, PostViewCounts counts, CancellationToken cancellationToken)
	{
		if (await AddToExistingAsync(db, key, counts, cancellationToken))
		{
			return;
		}

		db.PostViewDaily.Add(new()
		{
			PostId = key.PostId,
			Date = key.Date,
			Source = key.Source,
			Views = counts.Views,
			Visitors = counts.Visitors,
		});

		try
		{
			await db.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException)
		{
			// Either another instance inserted the row first, or the post is gone.
			db.ChangeTracker.Clear();
			if (!await AddToExistingAsync(db, key, counts, cancellationToken))
			{
				_logger.LogWarning("Dropped {Views} views of post {PostId}; it no longer exists.", counts.Views, key.PostId);
			}
		}
		finally
		{
			db.ChangeTracker.Clear();
		}
	}

	private static async Task<bool> AddToExistingAsync(DatabaseContext db, PostViewKey key, PostViewCounts counts, CancellationToken cancellationToken)
	{
		var updated = await db.PostViewDaily
			.Where(v => v.PostId == key.PostId && v.Date == key.Date && v.Source == key.Source)
			.ExecuteUpdateAsync(
				setters => setters
					.SetProperty(v => v.Views, v => v.Views + counts.Views)
					.SetProperty(v => v.Visitors, v => v.Visitors + counts.Visitors),
				cancellationToken);
		return updated > 0;
	}
}
