using Moq;
using MZikmund.DataContracts.Search;
using MZikmund.Web.Core.Features.Search;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Core.Tests.Features.Search;

public class SearchHandlerTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public async Task Handle_MapsHitsWithHighlightedTitleAndBodyExcerpt()
	{
		var id = Guid.NewGuid();
		var handler = CreateHandler(
			[
				new()
				{
					Kind = SearchResultKind.Post,
					Id = id,
					Title = "Navigation in Uno",
					Url = "/blog/navigation-in-uno",
					Abstract = "The abstract.",
					Body = "Frames make navigation simple.",
					PublishedDate = Now.AddDays(-2),
					Category = "Uno Platform",
					CategoryUrl = "/blog/categories/uno-platform",
				},
			]);

		var response = await handler.Handle(new("  navigation "), CancellationToken.None);

		Assert.Equal("navigation", response.Query);
		Assert.Equal(1, response.TotalCount);
		var item = Assert.Single(response.Results);
		Assert.Equal(SearchResultKind.Post, item.Kind);
		Assert.Equal(id, item.Id);
		Assert.Equal("/blog/navigation-in-uno", item.Url);
		Assert.Equal(Now.AddDays(-2), item.PublishedDate);
		Assert.Equal("Uno Platform", item.Category);
		Assert.Equal("/blog/categories/uno-platform", item.CategoryUrl);
		Assert.Equal([new("Navigation", true), new(" in Uno", false)], item.TitleSegments);
		Assert.Equal([new("Frames make ", false), new("navigation", true), new(" simple.", false)], item.Excerpt);
	}

	[Fact]
	public async Task Handle_FallsBackToTheAbstractWhenTheBodyDoesNotMatch()
	{
		var handler = CreateHandler(
			[
				new()
				{
					Kind = SearchResultKind.Post,
					Title = "Navigation",
					Url = "/blog/navigation",
					Abstract = "All about getting around.",
					Body = "Frames and pages.",
					PublishedDate = Now.AddDays(-2),
				},
			]);

		var response = await handler.Handle(new("navigation"), CancellationToken.None);

		Assert.Equal([new("All about getting around.", false)], Assert.Single(response.Results).Excerpt);
	}

	[Fact]
	public async Task Handle_ShowsAppDescriptions()
	{
		var handler = CreateHandler(
			[
				new()
				{
					Kind = SearchResultKind.App,
					Title = "Awaitick",
					Url = "/apps/awaitick",
					Abstract = "Live countdowns to the days you can't wait for.",
				},
			]);

		var item = Assert.Single((await handler.Handle(new("countdown"), CancellationToken.None)).Results);

		Assert.Equal(SearchResultKind.App, item.Kind);
		Assert.Null(item.PublishedDate);
		Assert.Contains(new SearchTextSegment("countdowns", true), item.Excerpt);
	}

	[Fact]
	public async Task Handle_HidesScheduledPostsUsingTheDateProvider()
	{
		var handler = CreateHandler(
			[
				new() { Kind = SearchResultKind.Post, Title = "Scheduled scoop", Url = "/blog/scoop", PublishedDate = Now.AddMinutes(1) },
			]);

		var response = await handler.Handle(new("scoop"), CancellationToken.None);

		Assert.Equal(0, response.TotalCount);
		Assert.Empty(response.Results);
	}

	[Fact]
	public async Task Handle_MapsTopics()
	{
		var handler = CreateHandler([], [new(SearchTopicKind.Tag, "Uno Platform", "uno-platform", [Now.AddDays(-1)])]);

		var topic = Assert.Single((await handler.Handle(new("uno"), CancellationToken.None)).Topics);

		Assert.Equal(SearchTopicKind.Tag, topic.Kind);
		Assert.Equal("Uno Platform", topic.DisplayName);
		Assert.Equal("uno-platform", topic.RouteName);
		Assert.Equal("/blog/tags/uno-platform", topic.Url);
		Assert.Equal(1, topic.PostCount);
	}

	[Fact]
	public async Task Handle_PagesAndTruncatesAnOverlongQuery()
	{
		var handler = CreateHandler(Enumerable.Range(1, 5)
			.Select(i => new SearchDocument { Kind = SearchResultKind.Post, Title = $"Tips {i}", Url = $"/blog/tips-{i}", PublishedDate = Now.AddDays(-i) })
			.ToArray());

		var paged = await handler.Handle(new("tips", Skip: 2, Take: 2), CancellationToken.None);
		var overlong = await handler.Handle(new(new string('x', 500)), CancellationToken.None);

		Assert.Equal(5, paged.TotalCount);
		Assert.Equal(["Tips 3", "Tips 4"], paged.Results.Select(result => result.Title));
		Assert.Equal(SearchIndex.MaxQueryLength, overlong.Query.Length);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public async Task Handle_ReturnsAnEmptyResponseForNoQuery(string? query)
	{
		var handler = CreateHandler([new() { Kind = SearchResultKind.Post, Title = "Anything", Url = "/blog/anything" }]);

		var response = await handler.Handle(new(query), CancellationToken.None);

		Assert.Equal("", response.Query);
		Assert.Equal(0, response.TotalCount);
		Assert.Empty(response.Results);
		Assert.Empty(response.Topics);
	}

	private static SearchHandler CreateHandler(SearchDocument[] documents, SearchTopicEntry[]? topics = null)
	{
		var index = SearchIndex.Build(documents, topics ?? []);

		Mock<ISearchIndexProvider> provider = new();
		provider.Setup(p => p.GetAsync(It.IsAny<CancellationToken>())).Returns(new ValueTask<SearchIndex>(index));

		Mock<IDateProvider> dateProvider = new();
		dateProvider.Setup(p => p.UtcNow).Returns(Now);

		return new(provider.Object, dateProvider.Object);
	}
}
