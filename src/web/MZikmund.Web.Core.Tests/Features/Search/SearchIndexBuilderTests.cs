using MZikmund.DataContracts.Search;
using MZikmund.Web.Core.Features.Search;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Tests.Features.Search;

public class SearchIndexBuilderTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public async Task BuildAsync_IndexesPublishedPostsOnly()
	{
		using CommentsDbFixture fixture = new();
		await SeedAsync(
			fixture,
			Post("Live scoop", PostStatus.Published, Now.AddDays(-1)),
			Post("Draft scoop", PostStatus.Draft, null),
			Post("Dated draft scoop", PostStatus.Draft, Now.AddDays(-1)),
			Post("Deleted scoop", PostStatus.Deleted, Now.AddDays(-1)),
			Post("Scheduled scoop", PostStatus.Published, Now.AddDays(1)));

		var index = await BuildAsync(fixture);

		// The scheduled post is in the index, but stays hidden until its date.
		Assert.Equal(2, index.DocumentCount);
		Assert.Equal(["Live scoop"], Titles(index.Search("scoop", Now)));
		Assert.Equal(["Scheduled scoop", "Live scoop"], Titles(index.Search("scoop", Now.AddDays(2))));
	}

	[Fact]
	public async Task BuildAsync_IndexesProseButNotCode()
	{
		using CommentsDbFixture fixture = new();
		var post = Post("Title", PostStatus.Published, Now.AddDays(-1));
		post.Abstract = "A **bold** abstract.";
		post.Content = "Some prose here.\n\n```csharp\nvar hiddenIdentifier = 1;\n```\n\nhttps://gist.github.com/MartinZikmund/abcdef0123456789\n\nUse `InlineSecret` wisely.";
		await SeedAsync(fixture, post);

		var index = await BuildAsync(fixture);

		var hit = Assert.Single(index.Search("prose", Now).Hits);
		Assert.Equal("/blog/title", hit.Document.Url);
		Assert.Equal(post.Id, hit.Document.Id);
		Assert.Equal("A bold abstract.", hit.Document.Abstract);
		Assert.Empty(index.Search("hiddenIdentifier", Now).Hits);
		Assert.Empty(index.Search("InlineSecret", Now).Hits);
		Assert.Empty(index.Search("gist", Now).Hits);
		Assert.Empty(index.Search("abcdef0123456789", Now).Hits);
	}

	[Fact]
	public async Task BuildAsync_FindsPostsByTagAndCategoryAndListsThemAsTopics()
	{
		using CommentsDbFixture fixture = new();
		TagEntity tag = new() { Id = Guid.NewGuid(), DisplayName = "XAML", RouteName = "xaml" };
		CategoryEntity category = new() { Id = Guid.NewGuid(), DisplayName = "Uno Platform", RouteName = "uno-platform" };
		var live = Post("First", PostStatus.Published, Now.AddDays(-2));
		var scheduled = Post("Second", PostStatus.Published, Now.AddDays(2));
		var draft = Post("Third", PostStatus.Draft, null);
		foreach (var post in new[] { live, scheduled, draft })
		{
			post.Tags.Add(tag);
			post.Categories.Add(category);
		}

		await SeedAsync(fixture, live, scheduled, draft);

		var index = await BuildAsync(fixture);

		var result = index.Search("xaml", Now);
		var hit = Assert.Single(result.Hits);
		Assert.Equal("First", hit.Document.Title);
		Assert.Equal("Uno Platform", hit.Document.Category);
		Assert.Equal("/blog/categories/uno-platform", hit.Document.CategoryUrl);

		var tagHit = Assert.Single(result.Topics);
		Assert.Equal((SearchTopicKind.Tag, "XAML", "/blog/tags/xaml", 1), (tagHit.Topic.Kind, tagHit.Topic.DisplayName, tagHit.Topic.Url, tagHit.PostCount));

		var categoryHit = Assert.Single(index.Search("uno", Now.AddDays(3)).Topics);
		Assert.Equal((SearchTopicKind.Category, "Uno Platform", 2), (categoryHit.Topic.Kind, categoryHit.Topic.DisplayName, categoryHit.PostCount));
	}

	[Fact]
	public async Task BuildAsync_LeavesOutTopicsWithoutPublishedPosts()
	{
		using CommentsDbFixture fixture = new();
		var draft = Post("Draft", PostStatus.Draft, null);
		draft.Tags.Add(new() { Id = Guid.NewGuid(), DisplayName = "Secret project", RouteName = "secret-project" });
		await SeedAsync(fixture, draft);

		var index = await BuildAsync(fixture);

		Assert.Empty(index.Search("secret", Now.AddYears(10)).Topics);
	}

	[Fact]
	public async Task BuildAsync_AddsStaticPagesAsApps()
	{
		using CommentsDbFixture fixture = new();
		SearchStaticContent content = new(
			[new("Fluent Stopwatch", "A clean, modern stopwatch with laps.", "/apps/stopwatch", ["Windows", "Web"])]);

		var index = await BuildAsync(fixture, content);

		var hit = Assert.Single(index.Search("stopwatch", Now).Hits);
		Assert.Equal(SearchResultKind.App, hit.Document.Kind);
		Assert.Equal("/apps/stopwatch", hit.Document.Url);
		Assert.Equal("A clean, modern stopwatch with laps.", hit.Document.Abstract);
		Assert.Null(hit.Document.PublishedDate);
		Assert.Single(index.Search("windows", Now).Hits);
	}

	private static async Task<SearchIndex> BuildAsync(CommentsDbFixture fixture, SearchStaticContent? content = null)
	{
		await using var context = fixture.CreateContext();
		return await SearchIndexBuilder.BuildAsync(context, content ?? SearchStaticContent.None);
	}

	private static async Task SeedAsync(CommentsDbFixture fixture, params PostEntity[] posts)
	{
		await using var context = fixture.CreateContext();
		context.Post.AddRange(posts);
		await context.SaveChangesAsync();
	}

	private static PostEntity Post(string title, PostStatus status, DateTimeOffset? published) =>
		new()
		{
			Id = Guid.NewGuid(),
			Title = title,
			RouteName = title.ToLowerInvariant().Replace(' ', '-'),
			Status = status,
			PublishedDate = published,
			LanguageCode = "en",
		};

	private static string[] Titles(SearchIndexResult result) => result.Hits.Select(hit => hit.Document.Title).ToArray();
}
