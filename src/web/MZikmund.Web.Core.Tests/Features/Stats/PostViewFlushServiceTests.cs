using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data.Entities;
using static MZikmund.Web.Core.Tests.Features.Stats.StatsSeed;

namespace MZikmund.Web.Core.Tests.Features.Stats;

public class PostViewFlushServiceTests
{
	[Fact]
	public async Task Shutdown_FlushesWhatIsLeft()
	{
		using CommentsDbFixture fixture = new();
		Guid postId;
		using (var db = fixture.CreateContext())
		{
			postId = AddPost(db).Id;
			await db.SaveChangesAsync();
		}

		ServiceCollection services = new();
		services.AddScoped(_ => fixture.CreateContext());
		PostViewBuffer buffer = new();
		PostViewFlusher flusher = new(buffer, services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), NullLogger<PostViewFlusher>.Instance);
		using PostViewFlushService service = new(flusher, new(), Clock(), NullLogger<PostViewFlushService>.Instance, TimeSpan.FromHours(1));

		await service.StartAsync(CancellationToken.None);
		buffer.Add(new(postId, Today, PostViewSource.Web), new(4, 3));
		await service.StopAsync(CancellationToken.None);

		using var check = fixture.CreateContext();
		var row = Assert.Single(check.PostViewDaily.AsNoTracking());
		Assert.Equal((4, 3), (row.Views, row.Visitors));
	}

	[Fact]
	public async Task Tick_ExpiresYesterdaysVisitors()
	{
		ServiceCollection services = new();
		PostViewFlusher flusher = new(new(), services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), NullLogger<PostViewFlusher>.Instance);
		UniqueVisitorTracker visitors = new();
		visitors.IsFirstVisit(Today.AddDays(-1), "203.0.113.7", Browser, Guid.NewGuid());
		using PostViewFlushService service = new(flusher, visitors, Clock(), NullLogger<PostViewFlushService>.Instance, TimeSpan.FromMilliseconds(20));

		await service.StartAsync(CancellationToken.None);
		var deadline = DateTime.UtcNow.AddSeconds(10);
		while (visitors.Count > 0 && DateTime.UtcNow < deadline)
		{
			await Task.Delay(20);
		}

		await service.StopAsync(CancellationToken.None);

		Assert.Equal(0, visitors.Count);
	}

	[Fact]
	public async Task Tick_FlushesPeriodically()
	{
		using CommentsDbFixture fixture = new();
		Guid postId;
		using (var db = fixture.CreateContext())
		{
			postId = AddPost(db).Id;
			await db.SaveChangesAsync();
		}

		ServiceCollection services = new();
		services.AddScoped(_ => fixture.CreateContext());
		PostViewBuffer buffer = new();
		PostViewFlusher flusher = new(buffer, services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), NullLogger<PostViewFlusher>.Instance);
		using PostViewFlushService service = new(flusher, new(), Clock(), NullLogger<PostViewFlushService>.Instance, TimeSpan.FromMilliseconds(50));

		buffer.Add(new(postId, Today, PostViewSource.Web), new(1, 1));
		await service.StartAsync(CancellationToken.None);
		var written = false;
		var deadline = DateTime.UtcNow.AddSeconds(10);
		while (!written && DateTime.UtcNow < deadline)
		{
			await Task.Delay(20);
			using var check = fixture.CreateContext();
			written = await check.PostViewDaily.AsNoTracking().AnyAsync();
		}

		// Checked before stopping, so the final flush cannot be what wrote it.
		await service.StopAsync(CancellationToken.None);

		Assert.True(written);
	}
}
