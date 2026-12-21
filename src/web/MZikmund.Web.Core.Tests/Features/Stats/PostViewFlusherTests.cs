using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;
using static MZikmund.Web.Core.Tests.Features.Stats.StatsSeed;

namespace MZikmund.Web.Core.Tests.Features.Stats;

public sealed class PostViewFlusherTests : IDisposable
{
	private readonly CommentsDbFixture _fixture = new();
	private readonly PostViewBuffer _buffer = new();

	public void Dispose() => _fixture.Dispose();

	private PostViewFlusher CreateFlusher(params IInterceptor[] interceptors)
	{
		ServiceCollection services = new();
		services.AddScoped(_ => _fixture.CreateContext(interceptors));
		return new(_buffer, services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), NullLogger<PostViewFlusher>.Instance);
	}

	private async Task<Guid> SeedPostAsync()
	{
		using var db = _fixture.CreateContext();
		var post = AddPost(db, routeName: $"post-{Guid.NewGuid():N}");
		await db.SaveChangesAsync();
		return post.Id;
	}

	private List<PostViewDailyEntity> Rows()
	{
		using var db = _fixture.CreateContext();
		return db.PostViewDaily.AsNoTracking().OrderBy(r => r.Source).ToList();
	}

	[Fact]
	public async Task NewKey_InsertsARow()
	{
		var postId = await SeedPostAsync();
		_buffer.Add(new(postId, Today, PostViewSource.Web), new(3, 2));

		await CreateFlusher().FlushAsync(CancellationToken.None);

		var row = Assert.Single(Rows());
		Assert.Equal((postId, Today, PostViewSource.Web, 3, 2), (row.PostId, row.Date, row.Source, row.Views, row.Visitors));
		Assert.True(_buffer.IsEmpty);
	}

	[Fact]
	public async Task ExistingRow_IsAddedTo()
	{
		var postId = await SeedPostAsync();
		using (var db = _fixture.CreateContext())
		{
			AddViews(db, postId, Today, views: 10, visitors: 4);
			await db.SaveChangesAsync();
		}

		_buffer.Add(new(postId, Today, PostViewSource.Web), new(3, 2));
		await CreateFlusher().FlushAsync(CancellationToken.None);

		var row = Assert.Single(Rows());
		Assert.Equal((13, 6), (row.Views, row.Visitors));
	}

	[Fact]
	public async Task RepeatedFlushes_Accumulate()
	{
		var postId = await SeedPostAsync();
		var flusher = CreateFlusher();

		_buffer.Add(new(postId, Today, PostViewSource.Web), new(1, 1));
		await flusher.FlushAsync(CancellationToken.None);
		_buffer.Add(new(postId, Today, PostViewSource.Web), new(1, 0));
		await flusher.FlushAsync(CancellationToken.None);

		var row = Assert.Single(Rows());
		Assert.Equal((2, 1), (row.Views, row.Visitors));
	}

	[Fact]
	public async Task Sources_AndDays_GetTheirOwnRows()
	{
		var postId = await SeedPostAsync();
		_buffer.Add(new(postId, Today, PostViewSource.Web), new(2, 1));
		_buffer.Add(new(postId, Today, PostViewSource.App), new(1, 1));
		_buffer.Add(new(postId, Today.AddDays(-1), PostViewSource.Web), new(5, 5));

		await CreateFlusher().FlushAsync(CancellationToken.None);

		Assert.Equal(3, Rows().Count);
	}

	[Fact]
	public async Task EmptyBuffer_TouchesNothing()
	{
		await CreateFlusher().FlushAsync(CancellationToken.None);

		Assert.Empty(Rows());
	}

	[Fact]
	public async Task PostDeletedBeforeTheFlush_IsDropped_OthersAreWritten()
	{
		var postId = await SeedPostAsync();
		_buffer.Add(new(Guid.NewGuid(), Today, PostViewSource.Web), new(1, 1));
		_buffer.Add(new(postId, Today, PostViewSource.Web), new(1, 1));

		await CreateFlusher().FlushAsync(CancellationToken.None);

		Assert.Equal(postId, Assert.Single(Rows()).PostId);
		Assert.True(_buffer.IsEmpty);
	}

	[Fact]
	public async Task DatabaseFailure_PutsTheCountsBack()
	{
		var postId = await SeedPostAsync();
		PostViewKey key = new(postId, Today, PostViewSource.Web);
		_buffer.Add(key, new(2, 1));

		await Assert.ThrowsAnyAsync<Exception>(() => CreateFlusher(new FailingInterceptor()).FlushAsync(CancellationToken.None));

		Assert.Equal(new PostViewCounts(2, 1), _buffer.Drain()[key]);
	}

	private sealed class FailingInterceptor : DbCommandInterceptor
	{
		public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
			DbCommand command,
			CommandEventData eventData,
			InterceptionResult<int> result,
			CancellationToken cancellationToken = default) =>
			throw new InvalidOperationException("Database is down.");

		public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
			DbCommand command,
			CommandEventData eventData,
			InterceptionResult<DbDataReader> result,
			CancellationToken cancellationToken = default) =>
			throw new InvalidOperationException("Database is down.");
	}
}
