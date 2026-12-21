using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Data.Entities;
using static MZikmund.Web.Core.Tests.Features.Stats.StatsSeed;

namespace MZikmund.Web.Core.Tests.Features.Stats;

public class PostViewBufferTests
{
	[Fact]
	public void Add_SumsCountsPerKey()
	{
		PostViewBuffer buffer = new();
		PostViewKey web = new(Guid.NewGuid(), Today, PostViewSource.Web);
		PostViewKey app = web with { Source = PostViewSource.App };

		buffer.Add(web, new(1, 1));
		buffer.Add(web, new(1, 0));
		buffer.Add(app, new(1, 1));

		var drained = buffer.Drain();
		Assert.Equal(new PostViewCounts(2, 1), drained[web]);
		Assert.Equal(new PostViewCounts(1, 1), drained[app]);
	}

	[Fact]
	public void Drain_EmptiesTheBuffer()
	{
		PostViewBuffer buffer = new();
		buffer.Add(new(Guid.NewGuid(), Today, PostViewSource.Web), new(1, 1));

		buffer.Drain();

		Assert.True(buffer.IsEmpty);
		Assert.Empty(buffer.Drain());
	}

	[Fact]
	public async Task ConcurrentAdds_AreNotLost()
	{
		PostViewBuffer buffer = new();
		PostViewKey key = new(Guid.NewGuid(), Today, PostViewSource.Web);
		var total = 0;

		var adders = Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
		{
			for (var i = 0; i < 1000; i++)
			{
				buffer.Add(key, new(1, 0));
			}
		}));
		var drainer = Task.Run(async () =>
		{
			for (var i = 0; i < 50; i++)
			{
				total += buffer.Drain().GetValueOrDefault(key).Views;
				await Task.Yield();
			}
		});
		await Task.WhenAll(adders.Append(drainer));
		total += buffer.Drain().GetValueOrDefault(key).Views;

		Assert.Equal(8000, total);
	}
}
