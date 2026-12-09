using System.Linq.Expressions;
using System.Xml.Linq;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Categories;
using MZikmund.Web.Core.Features.Sitemap;
using MZikmund.Web.Core.Features.Tags;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Core.Tests.Features.Sitemap;

public class GetSitemapHandlerTests
{
	private static readonly XNamespace Ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
	private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);
	private static readonly string[] StaticPaths = ["/contact", "/apps/Foo"];

	[Fact]
	public async Task Handle_ListsPublishedPostsWithLastModifiedAndSkipsDraftsScheduledAndDeleted()
	{
		List<PostEntity> context = new();
		AddPost(context, "live", PostStatus.Published, Now.AddDays(-10), lastModified: Now.AddDays(-2));
		AddPost(context, "never-edited", PostStatus.Published, Now.AddDays(-5), lastModified: null);
		AddPost(context, "draft", PostStatus.Draft, null);
		AddPost(context, "scheduled", PostStatus.Published, Now.AddDays(3));
		AddPost(context, "deleted", PostStatus.Deleted, Now.AddDays(-1));

		var urls = ParseUrls(await CreateHandler(context).Handle(new("https://example.com", StaticPaths), CancellationToken.None));

		Assert.Equal("2026-12-07T12:00:00Z", urls["https://example.com/blog/live"]);
		Assert.Equal("2026-12-04T12:00:00Z", urls["https://example.com/blog/never-edited"]);
		Assert.DoesNotContain("https://example.com/blog/draft", urls.Keys);
		Assert.DoesNotContain("https://example.com/blog/scheduled", urls.Keys);
		Assert.DoesNotContain("https://example.com/blog/deleted", urls.Keys);
	}

	[Fact]
	public async Task Handle_IncludesStaticPagesAndOnlyCategoriesAndTagsWithPosts()
	{
		List<PostEntity> context = new();
		var handler = CreateHandler(
			context,
			categories: [new() { RouteName = "net", PostCount = 2 }, new() { RouteName = "empty", PostCount = 0 }],
			tags: [new() { RouteName = "uno", PostCount = 1 }, new() { RouteName = "unused", PostCount = 0 }]);

		var urls = ParseUrls(await handler.Handle(new("https://example.com/", StaticPaths), CancellationToken.None));

		Assert.Contains("https://example.com/", urls.Keys);
		Assert.Contains("https://example.com/blog", urls.Keys);
		Assert.Contains("https://example.com/blog/categories/net", urls.Keys);
		Assert.DoesNotContain("https://example.com/blog/categories/empty", urls.Keys);
		Assert.Contains("https://example.com/blog/tags/uno", urls.Keys);
		Assert.DoesNotContain("https://example.com/blog/tags/unused", urls.Keys);
		Assert.Contains("https://example.com/contact", urls.Keys);
		Assert.Contains("https://example.com/apps/Foo", urls.Keys);
	}

	[Fact]
	public async Task Handle_ServesFromCacheUntilInvalidated()
	{
		List<PostEntity> context = new();
		Cache cache = new(new MemoryCache(new MemoryCacheOptions()));
		var handler = CreateHandler(context, cache: cache);
		AddPost(context, "first", PostStatus.Published, Now.AddDays(-1));
		await handler.Handle(new("https://example.com", StaticPaths), CancellationToken.None);

		AddPost(context, "second", PostStatus.Published, Now.AddDays(-1));

		var cached = ParseUrls(await handler.Handle(new("https://other.example", StaticPaths), CancellationToken.None));
		Assert.Contains("https://other.example/blog/first", cached.Keys);
		Assert.DoesNotContain("https://other.example/blog/second", cached.Keys);

		await cache.RemoveAsync(GetSitemapHandler.CacheKey);
		var fresh = ParseUrls(await handler.Handle(new("https://example.com", StaticPaths), CancellationToken.None));
		Assert.Contains("https://example.com/blog/second", fresh.Keys);
	}

	private static GetSitemapHandler CreateHandler(
		List<PostEntity> context,
		CategoryWithPostCount[]? categories = null,
		TagWithPostCount[]? tags = null,
		ICache? cache = null)
	{
		Mock<IMediator> mediator = new();
		mediator
			.Setup(m => m.Send(It.IsAny<GetCategoriesWithPostCountQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(categories ?? []);
		mediator
			.Setup(m => m.Send(It.IsAny<GetTagsWithPostCountQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(tags ?? []);

		Mock<IDateProvider> dateProvider = new();
		dateProvider.SetupGet(d => d.UtcNow).Returns(Now);

		return new(
			CreateRepository(context),
			mediator.Object,
			cache ?? new Cache(new MemoryCache(new MemoryCacheOptions())),
			dateProvider.Object);
	}

	// The real repository runs the specification in SQL; SQLite cannot compare DateTimeOffset, so apply it in memory.
	private static IRepository<PostEntity> CreateRepository(List<PostEntity> posts)
	{
		Mock<IRepository<PostEntity>> repository = new();
		repository
			.Setup(r => r.SelectAsync(It.IsAny<ISpecification<PostEntity>>(), It.IsAny<Expression<Func<PostEntity, SitemapPost>>>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync((ISpecification<PostEntity> spec, Expression<Func<PostEntity, SitemapPost>> selector, CancellationToken _) =>
				(IReadOnlyList<SitemapPost>)posts.Where(spec.Criteria!.Compile()).Select(selector.Compile()).ToList());
		return repository.Object;
	}

	private static void AddPost(List<PostEntity> context, string routeName, PostStatus status, DateTimeOffset? published, DateTimeOffset? lastModified = null) =>
		context.Add(new PostEntity
		{
			Id = Guid.NewGuid(),
			Title = routeName,
			RouteName = routeName,
			LanguageCode = "en-US",
			Content = "content",
			Abstract = "abstract",
			Status = status,
			CreatedDate = Now.AddYears(-1),
			PublishedDate = published,
			LastModifiedDate = lastModified,
		});

	private static Dictionary<string, string?> ParseUrls(string xml) =>
		XDocument.Parse(xml).Root!.Elements(Ns + "url")
			.ToDictionary(u => u.Element(Ns + "loc")!.Value, u => u.Element(Ns + "lastmod")?.Value);
}
