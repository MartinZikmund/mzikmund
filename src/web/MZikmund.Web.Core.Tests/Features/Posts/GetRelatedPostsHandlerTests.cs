using AutoMapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Mappings;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Core.Tests.Features.Posts;

public class GetRelatedPostsHandlerTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
	private static readonly TagEntity Uno = new() { Id = Guid.NewGuid(), DisplayName = "Uno", RouteName = "uno" };

	[Fact]
	public async Task Handle_HidesDraftsScheduledAndDeletedPosts()
	{
		List<PostEntity> context = new();
		var current = Add(context, "current", PostStatus.Published, 10);
		Add(context, "live", PostStatus.Published, 20);
		Add(context, "draft", PostStatus.Draft, null);
		Add(context, "scheduled", PostStatus.Published, -3);
		Add(context, "deleted", PostStatus.Deleted, 5);

		var result = await CreateHandler(context).Handle(new(ToPost(current)), CancellationToken.None);

		Assert.Equal(["live"], result.Related.Select(p => p.RouteName));
		Assert.Equal("live", result.Older?.RouteName);
		Assert.Null(result.Newer);
	}

	[Fact]
	public async Task Handle_ReturnsNeighboursByPublishDate()
	{
		List<PostEntity> context = new();
		Add(context, "oldest", PostStatus.Published, 100);
		Add(context, "older", PostStatus.Published, 50);
		var current = Add(context, "current", PostStatus.Published, 30);
		Add(context, "newer", PostStatus.Published, 10);
		Add(context, "newest", PostStatus.Published, 1);

		var result = await CreateHandler(context).Handle(new(ToPost(current)), CancellationToken.None);

		Assert.Equal("older", result.Older?.RouteName);
		Assert.Equal("newer", result.Newer?.RouteName);
	}

	[Fact]
	public async Task Handle_RanksBySharedTagsAndExcludesTheCurrentPost()
	{
		List<PostEntity> context = new();
		var current = Add(context, "current", PostStatus.Published, 10, Uno);
		Add(context, "recent-unrelated", PostStatus.Published, 1);
		Add(context, "tagged", PostStatus.Published, 200, Uno);

		var result = await CreateHandler(context).Handle(new(ToPost(current)), CancellationToken.None);

		Assert.Equal(["tagged", "recent-unrelated"], result.Related.Select(p => p.RouteName));
	}

	[Fact]
	public async Task Handle_ServesFromCacheUntilInvalidated()
	{
		List<PostEntity> context = new();
		Cache cache = new(new MemoryCache(new MemoryCacheOptions()));
		var current = Add(context, "current", PostStatus.Published, 10);
		Add(context, "first", PostStatus.Published, 20);
		var handler = CreateHandler(context, cache);
		await handler.Handle(new(ToPost(current)), CancellationToken.None);

		Add(context, "second", PostStatus.Published, 30);

		var cached = await handler.Handle(new(ToPost(current)), CancellationToken.None);
		Assert.Equal(["first"], cached.Related.Select(p => p.RouteName));

		await cache.RemoveAsync(GetRelatedPostsHandler.CacheKey);
		var fresh = await handler.Handle(new(ToPost(current)), CancellationToken.None);
		Assert.Equal(["first", "second"], fresh.Related.Select(p => p.RouteName));
	}

	private static GetRelatedPostsHandler CreateHandler(List<PostEntity> context, ICache? cache = null)
	{
		cache ??= new Cache(new MemoryCache(new MemoryCacheOptions()));
		Mock<IDateProvider> dateProvider = new();
		dateProvider.SetupGet(d => d.UtcNow).Returns(Now);

		// The real repository runs the specification in SQL; SQLite cannot compare DateTimeOffset, so apply it in memory.
		Mock<IRepository<PostEntity>> repository = new();
		repository
			.Setup(r => r.ListAsync(It.IsAny<ISpecification<PostEntity>>()))
			.ReturnsAsync((ISpecification<PostEntity> spec) =>
				(IReadOnlyList<PostEntity>)context.Where(spec.Criteria!.Compile()).ToList());

		var mapper = new MapperConfiguration(c => { c.AddProfile<PostMap>(); c.AddProfile<TagMap>(); c.AddProfile<CatgegoryMap>(); }, NullLoggerFactory.Instance).CreateMapper();
		return new(repository.Object, mapper, cache, dateProvider.Object, new ReadingTimeProvider(cache));
	}

	private static PostEntity Add(List<PostEntity> context, string routeName, PostStatus status, int? ageDays, params TagEntity[] tags)
	{
		PostEntity post = new()
		{
			Id = Guid.NewGuid(),
			Title = routeName,
			RouteName = routeName,
			LanguageCode = "en-US",
			Content = "content",
			Abstract = "abstract",
			Status = status,
			PublishedDate = ageDays is { } days ? Now.AddDays(-days) : null,
		};
		foreach (var tag in tags)
		{
			post.Tags.Add(tag);
		}

		context.Add(post);
		return post;
	}

	private static Post ToPost(PostEntity entity) =>
		new()
		{
			Id = entity.Id,
			RouteName = entity.RouteName,
			PublishedDate = entity.PublishedDate,
			Tags = entity.Tags.Select(t => new Tag { Id = t.Id }).ToArray(),
		};
}
