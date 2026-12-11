using System.Linq.Expressions;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Categories;
using MZikmund.Web.Core.Features.LlmsTxt;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Core.Tests.Features.LlmsTxt;

public class GetLlmsTxtHandlerTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public async Task Handle_HasH1BlockquoteAndSectionsWithKeyPagesAndFeeds()
	{
		var text = await CreateHandler([]).Handle(new("https://example.com/"), CancellationToken.None);

		var lines = text.Split('\n');
		Assert.Equal("# Martin Zikmund", lines[0]);
		Assert.StartsWith("> ", lines[2]);
		Assert.Contains("## Pages", text);
		Assert.Contains("- [About](https://example.com/about)", text);
		Assert.Contains("- [Speaking](https://example.com/speaking)", text);
		Assert.Contains("- [Open source](https://example.com/open-source)", text);
		Assert.Contains("- [Blog](https://example.com/blog)", text);
		Assert.Contains("- [Apps](https://example.com/apps)", text);
		Assert.Contains("- [Videos](https://example.com/videos)", text);
		Assert.Contains("- [Contact](https://example.com/contact)", text);
		Assert.Contains("- [Colophon](https://example.com/colophon)", text);
		Assert.Contains("## Feeds", text);
		Assert.Contains("(https://example.com/rss)", text);
		Assert.Contains("(https://example.com/atom)", text);
		Assert.DoesNotContain("## Latest posts", text);
	}

	[Fact]
	public async Task Handle_ListsLatestVisiblePostsNewestFirstAndSkipsDraftsScheduledAndDeleted()
	{
		List<PostEntity> context = new();
		AddPost(context, "older", PostStatus.Published, Now.AddDays(-10), "Older post", "Older abstract");
		AddPost(context, "newer", PostStatus.Published, Now.AddDays(-1), "Newer post", "Newer abstract");
		AddPost(context, "draft", PostStatus.Draft, null, "Draft post");
		AddPost(context, "scheduled", PostStatus.Published, Now.AddDays(3), "Scheduled post");
		AddPost(context, "deleted", PostStatus.Deleted, Now.AddDays(-1), "Deleted post");

		var text = await CreateHandler(context).Handle(new("https://example.com"), CancellationToken.None);

		Assert.Contains("- [Newer post](https://example.com/blog/newer): Newer abstract", text);
		Assert.True(text.IndexOf("blog/newer", StringComparison.Ordinal) < text.IndexOf("blog/older", StringComparison.Ordinal));
		Assert.DoesNotContain("draft", text);
		Assert.DoesNotContain("Scheduled post", text);
		Assert.DoesNotContain("Deleted post", text);
	}

	[Fact]
	public async Task Handle_LimitsPostsToLatestCount()
	{
		List<PostEntity> context = new();
		for (var i = 0; i < GetLlmsTxtHandler.LatestPostCount + 5; i++)
		{
			AddPost(context, $"post-{i}", PostStatus.Published, Now.AddDays(-i - 1), $"Post {i}");
		}

		var text = await CreateHandler(context).Handle(new("https://example.com"), CancellationToken.None);

		Assert.Equal(GetLlmsTxtHandler.LatestPostCount, text.Split('\n').Count(l => l.Contains("/blog/post-")));
		Assert.DoesNotContain("blog/post-24)", text);
	}

	[Fact]
	public async Task Handle_ListsTopCategoriesByPostCountSkippingEmptyOnes()
	{
		var handler = CreateHandler(
			[],
			categories:
			[
				new() { RouteName = "small", DisplayName = "Small", PostCount = 1 },
				new() { RouteName = "empty", DisplayName = "Empty", PostCount = 0 },
				new() { RouteName = "big", DisplayName = "Big", PostCount = 9 },
			]);

		var text = await handler.Handle(new("https://example.com"), CancellationToken.None);

		Assert.Contains("- [Big](https://example.com/blog/categories/big): 9 posts", text);
		Assert.Contains("- [Small](https://example.com/blog/categories/small): 1 post", text);
		Assert.DoesNotContain("Empty", text);
		Assert.True(text.IndexOf("Big", StringComparison.Ordinal) < text.IndexOf("Small", StringComparison.Ordinal));
	}

	[Fact]
	public async Task Handle_EmitsLowercaseCanonicalUrls()
	{
		List<PostEntity> context = new();
		AddPost(context, "Bringing-the-DOOM-to-Uno-Platform", PostStatus.Published, Now.AddDays(-1), "DOOM");
		var handler = CreateHandler(context, categories: [new() { RouteName = "Uno-Platform", DisplayName = "Uno Platform", PostCount = 3 }]);

		var text = await handler.Handle(new("https://example.com"), CancellationToken.None);

		Assert.Contains("(https://example.com/blog/bringing-the-doom-to-uno-platform)", text);
		Assert.Contains("(https://example.com/blog/categories/uno-platform)", text);
		Assert.DoesNotContain("DOOM-to", text);
	}

	[Fact]
	public async Task Handle_ExcludesUncategorizedCategory()
	{
		var handler = CreateHandler(
			[],
			categories:
			[
				new() { RouteName = "Uncategorized", DisplayName = "Uncategorized", PostCount = 50 },
				new() { RouteName = "csharp", DisplayName = "C#", PostCount = 5 },
			]);

		var text = await handler.Handle(new("https://example.com"), CancellationToken.None);

		Assert.DoesNotContain("ncategorized", text);
		Assert.Contains("- [C#](https://example.com/blog/categories/csharp): 5 posts", text);
	}

	[Fact]
	public async Task Handle_EscapesTitlesAndFlattensMultilineAbstracts()
	{
		List<PostEntity> context = new();
		AddPost(context, "tricky", PostStatus.Published, Now.AddDays(-1), "Using [brackets] and \\ slashes", "First line.\r\n\r\nSecond   line.");

		var text = await CreateHandler(context).Handle(new("https://example.com"), CancellationToken.None);

		Assert.Contains("- [Using \\[brackets\\] and \\\\ slashes](https://example.com/blog/tricky): First line. Second line.", text);
	}

	[Fact]
	public async Task Handle_DecodesHtmlEntitiesAndStripsTags()
	{
		List<PostEntity> context = new();
		AddPost(context, "html", PostStatus.Published, Now.AddDays(-1), "UWP &amp; WinUI", "A <b>bold</b> &quot;claim&quot;.");

		var text = await CreateHandler(context).Handle(new("https://example.com"), CancellationToken.None);

		Assert.Contains("- [UWP & WinUI](https://example.com/blog/html): A bold \"claim\".", text);
	}

	[Fact]
	public async Task Handle_TruncatesLongAbstracts()
	{
		List<PostEntity> context = new();
		AddPost(context, "long", PostStatus.Published, Now.AddDays(-1), "Long", new string('a', 500));

		var text = await CreateHandler(context).Handle(new("https://example.com"), CancellationToken.None);

		var line = text.Split('\n').Single(l => l.Contains("/blog/long"));
		Assert.EndsWith("…", line);
		Assert.True(line.Length < "- [Long](https://example.com/blog/long): ".Length + 201);
	}

	[Fact]
	public async Task Handle_ServesFromCacheUntilInvalidated()
	{
		List<PostEntity> context = new();
		Cache cache = new(new MemoryCache(new MemoryCacheOptions()));
		var handler = CreateHandler(context, cache: cache);
		AddPost(context, "first", PostStatus.Published, Now.AddDays(-1), "First");
		await handler.Handle(new("https://example.com"), CancellationToken.None);

		AddPost(context, "second", PostStatus.Published, Now.AddDays(-1), "Second");

		var cached = await handler.Handle(new("https://other.example"), CancellationToken.None);
		Assert.Contains("https://other.example/blog/first", cached);
		Assert.DoesNotContain("blog/second", cached);

		await cache.RemoveAsync(GetLlmsTxtHandler.CacheKey);
		var fresh = await handler.Handle(new("https://example.com"), CancellationToken.None);
		Assert.Contains("https://example.com/blog/second", fresh);
	}

	private static GetLlmsTxtHandler CreateHandler(
		List<PostEntity> context,
		CategoryWithPostCount[]? categories = null,
		ICache? cache = null)
	{
		Mock<IMediator> mediator = new();
		mediator
			.Setup(m => m.Send(It.IsAny<GetCategoriesWithPostCountQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(categories ?? []);

		Mock<IDateProvider> dateProvider = new();
		dateProvider.SetupGet(d => d.UtcNow).Returns(Now);

		return new(
			CreateRepository(context),
			mediator.Object,
			cache ?? new Cache(new MemoryCache(new MemoryCacheOptions())),
			dateProvider.Object);
	}

	// SQLite cannot compare DateTimeOffset, so apply the specification in memory.
	private static IRepository<PostEntity> CreateRepository(List<PostEntity> posts)
	{
		Mock<IRepository<PostEntity>> repository = new();
		repository
			.Setup(r => r.SelectAsync(It.IsAny<ISpecification<PostEntity>>(), It.IsAny<Expression<Func<PostEntity, LlmsPost>>>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync((ISpecification<PostEntity> spec, Expression<Func<PostEntity, LlmsPost>> selector, CancellationToken _) =>
			{
				var query = posts.Where(spec.Criteria!.Compile());
				query = query.OrderByDescending(spec.OrderByDescending!.Compile(), Comparer<object?>.Default);
				if (spec.IsPagingEnabled)
				{
					query = query.Skip(spec.Skip).Take(spec.Take);
				}

				return (IReadOnlyList<LlmsPost>)query.Select(selector.Compile()).ToList();
			});
		return repository.Object;
	}

	private static void AddPost(List<PostEntity> context, string routeName, PostStatus status, DateTimeOffset? published, string title, string abstractText = "abstract") =>
		context.Add(new PostEntity
		{
			Id = Guid.NewGuid(),
			Title = title,
			RouteName = routeName,
			LanguageCode = "en-US",
			Content = "content",
			Abstract = abstractText,
			Status = status,
			CreatedDate = Now.AddYears(-1),
			PublishedDate = published,
		});
}
