using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Posts;

namespace MZikmund.Web.Core.Tests.Features.Posts;

public class RelatedPostsRankerTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);
	private static readonly Tag Uno = new() { Id = Guid.NewGuid(), RouteName = "uno" };
	private static readonly Tag Wasm = new() { Id = Guid.NewGuid(), RouteName = "wasm" };
	private static readonly Category Dotnet = new() { Id = Guid.NewGuid(), RouteName = "dotnet" };

	[Fact]
	public void Rank_ExcludesTheCurrentPost()
	{
		var current = Post("current", 10, [Uno]);
		var other = Post("other", 20, [Uno]);

		var result = Rank([current, other], current, [Uno], []);

		Assert.Equal([other], result);
	}

	[Fact]
	public void Rank_PrefersSharedTagsOverCategories()
	{
		var current = Post("current", 1, [Uno], [Dotnet]);
		var sameCategory = Post("category", 5, [], [Dotnet]);
		var sameTag = Post("tag", 400, [Uno], []);

		var result = Rank([current, sameCategory, sameTag], current, [Uno], [Dotnet]);

		Assert.Equal(["tag", "category"], result.Select(p => p.RouteName));
	}

	[Fact]
	public void Rank_PrefersMoreSharedTags()
	{
		var current = Post("current", 1, [Uno, Wasm]);
		var one = Post("one", 5, [Uno]);
		var two = Post("two", 300, [Uno, Wasm]);

		var result = Rank([current, one, two], current, [Uno, Wasm], []);

		Assert.Equal("two", result[0].RouteName);
	}

	[Fact]
	public void Rank_BreaksTiesWithRecency()
	{
		var current = Post("current", 1, [Uno]);
		var older = Post("older", 400, [Uno]);
		var newer = Post("newer", 10, [Uno]);

		var result = Rank([current, older, newer], current, [Uno], []);

		Assert.Equal(["newer", "older"], result.Select(p => p.RouteName));
	}

	[Fact]
	public void Rank_FillsWithLatestPostsWhenThereAreNotEnoughMatches()
	{
		var current = Post("current", 1, [Uno]);
		var match = Post("match", 300, [Uno]);
		var latest = Post("latest", 2, []);
		var later = Post("later", 3, []);
		var oldest = Post("oldest", 900, []);

		var result = Rank([current, oldest, later, match, latest], current, [Uno], []);

		Assert.Equal(["match", "latest", "later"], result.Select(p => p.RouteName));
	}

	[Fact]
	public void Rank_ReturnsOnlyWhatExistsWhenTheBlogIsSmall()
	{
		var current = Post("current", 1, []);
		var only = Post("only", 2, []);

		Assert.Equal([only], Rank([current, only], current, [], []));
	}

	[Fact]
	public void Rank_SkipsPostsThatAreNotPublishedYet()
	{
		var current = Post("current", 1, [Uno]);
		var scheduled = Post("scheduled", -5, [Uno]);
		var draft = Post("draft", 0, [Uno]);
		draft.PublishedDate = null;

		var result = Rank([current, scheduled, draft], current, [Uno], []);

		Assert.Empty(result);
	}

	private static IReadOnlyList<PostListItem> Rank(PostListItem[] candidates, PostListItem current, Tag[] tags, Category[] categories) =>
		RelatedPostsRanker.Rank(
			candidates,
			current.Id,
			tags.Select(t => t.Id).ToHashSet(),
			categories.Select(c => c.Id).ToHashSet(),
			Now,
			3);

	private static PostListItem Post(string routeName, int ageDays, Tag[] tags, Category[]? categories = null) =>
		new()
		{
			Id = Guid.NewGuid(),
			RouteName = routeName,
			Title = routeName,
			PublishedDate = Now.AddDays(-ageDays),
			Tags = tags,
			Categories = categories ?? [],
		};
}
