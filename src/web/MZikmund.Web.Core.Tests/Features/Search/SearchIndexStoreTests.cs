using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.Web.Core.Features.Search;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Tests.Features.Search;

public class SearchIndexStoreTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public async Task GetAsync_WaitsForTheFirstBuild()
	{
		using CommentsDbFixture fixture = new();
		AddPost(fixture, "First post");
		using var services = CreateServices(fixture);
		var store = CreateStore(services);

		var pending = store.GetAsync().AsTask();
		Assert.False(pending.IsCompleted);

		await store.RebuildAsync();

		Assert.Equal(1, (await pending).DocumentCount);
	}

	[Fact]
	public async Task RebuildAsync_SwapsInANewSnapshotAndLeavesTheOldOneUntouched()
	{
		using CommentsDbFixture fixture = new();
		AddPost(fixture, "First post");
		using var services = CreateServices(fixture);
		var store = CreateStore(services);
		await store.RebuildAsync();
		var before = await store.GetAsync();

		AddPost(fixture, "Second post");
		await store.RebuildAsync();
		var after = await store.GetAsync();

		Assert.NotSame(before, after);
		Assert.Equal(1, before.Search("post", Now).TotalCount);
		Assert.Equal(2, after.Search("post", Now).TotalCount);
	}

	[Fact]
	public async Task GiveUpOnFirstBuild_ServesAnEmptyIndexUntilABuildSucceeds()
	{
		using CommentsDbFixture fixture = new();
		AddPost(fixture, "First post");
		using var services = CreateServices(fixture);
		var store = CreateStore(services);

		store.GiveUpOnFirstBuild();
		Assert.Same(SearchIndex.Empty, await store.GetAsync());

		await store.RebuildAsync();
		Assert.Equal(1, (await store.GetAsync()).DocumentCount);
	}

	[Fact]
	public async Task GetAsync_HonoursCancellationWhileWaiting()
	{
		using CommentsDbFixture fixture = new();
		using var services = CreateServices(fixture);
		var store = CreateStore(services);
		using CancellationTokenSource cancellation = new();

		var pending = store.GetAsync(cancellation.Token).AsTask();
		await cancellation.CancelAsync();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
	}

	[Fact]
	public async Task RequestRebuild_WakesTheWaiterOnceHoweverOftenItIsCalled()
	{
		using CommentsDbFixture fixture = new();
		using var services = CreateServices(fixture);
		var store = CreateStore(services);

		store.RequestRebuild();
		store.RequestRebuild();
		store.RequestRebuild();

		// Three requests collapse into one.
		Assert.True(await store.WaitForRebuildRequestAsync(TimeSpan.FromSeconds(5), CancellationToken.None));
		Assert.False(await store.WaitForRebuildRequestAsync(TimeSpan.Zero, CancellationToken.None));
	}

	[Fact]
	public async Task InvalidationBehavior_RequestsARebuildOnlyAfterTheCommandSucceeds()
	{
		Mock<ISearchIndexProvider> provider = new();
		SearchIndexInvalidationBehavior<Invalidating, string> behavior = new(provider.Object);

		await Assert.ThrowsAsync<InvalidOperationException>(() =>
			behavior.Handle(new(), _ => throw new InvalidOperationException(), CancellationToken.None));
		provider.Verify(p => p.RequestRebuild(), Times.Never);

		var response = await behavior.Handle(new(), _ => Task.FromResult("done"), CancellationToken.None);

		Assert.Equal("done", response);
		provider.Verify(p => p.RequestRebuild(), Times.Once);
	}

	[Theory]
	[InlineData(typeof(MZikmund.Web.Core.Features.Posts.CreatePostCommand))]
	[InlineData(typeof(MZikmund.Web.Core.Features.Posts.UpdatePostCommand))]
	[InlineData(typeof(MZikmund.Web.Core.Features.Posts.DeletePostCommand))]
	[InlineData(typeof(MZikmund.Web.Core.Features.Tags.UpdateTagCommand))]
	[InlineData(typeof(MZikmund.Web.Core.Features.Tags.DeleteTagCommand))]
	[InlineData(typeof(MZikmund.Web.Core.Features.Categories.UpdateCategoryCommand))]
	[InlineData(typeof(MZikmund.Web.Core.Features.Categories.DeleteCategoryCommand))]
	public void ContentCommands_InvalidateTheIndex(Type command) =>
		Assert.True(typeof(IInvalidatesSearchIndex).IsAssignableFrom(command));

	private static ServiceProvider CreateServices(CommentsDbFixture fixture) =>
		new ServiceCollection()
			.AddScoped<DatabaseContext>(_ => fixture.CreateContext())
			.BuildServiceProvider();

	private static SearchIndexStore CreateStore(ServiceProvider services) =>
		new(services.GetRequiredService<IServiceScopeFactory>(), SearchStaticContent.None, NullLogger<SearchIndexStore>.Instance);

	private static void AddPost(CommentsDbFixture fixture, string title)
	{
		using var context = fixture.CreateContext();
		context.Post.Add(new()
		{
			Id = Guid.NewGuid(),
			Title = title,
			RouteName = title.ToLowerInvariant().Replace(' ', '-'),
			Status = PostStatus.Published,
			PublishedDate = Now.AddDays(-1),
			LanguageCode = "en",
		});
		context.SaveChanges();
	}

	private sealed record Invalidating : IRequest<string>, IInvalidatesSearchIndex;
}
