using MZikmund.DataContracts.Search;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Tests.Features.Search;

public class SearchIndexTests
{
	private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	[InlineData("?!")]
	public void Search_ReturnsNothingForAnEmptyQuery(string? query)
	{
		var index = SearchIndex.Build([Post("Anything")], []);

		var result = index.Search(query, Now);

		Assert.Equal(0, result.TotalCount);
		Assert.Empty(result.Hits);
	}

	[Fact]
	public void Search_OnAnEmptyIndex_ReturnsNothing() =>
		Assert.Empty(SearchIndex.Empty.Search("uno", Now).Hits);

	[Fact]
	public void Search_RanksTitleOverKeywordsOverAbstractOverBody()
	{
		var index = SearchIndex.Build(
			[
				Post("In body", body: "All about the navigation of things."),
				Post("In abstract", @abstract: "A navigation primer."),
				Post("In keywords", keywords: ["Navigation"]),
				Post("Navigation basics"),
			],
			[]);

		var titles = Titles(index.Search("navigation", Now));

		Assert.Equal(["Navigation basics", "In keywords", "In abstract", "In body"], titles);
	}

	[Fact]
	public void Search_RepeatsInTheBodyNeverOutrankAnAbstractMatch()
	{
		var index = SearchIndex.Build(
			[
				Post("Repeated", body: string.Join(' ', Enumerable.Repeat("binding", 500))),
				Post("Abstract", @abstract: "About binding."),
			],
			[]);

		Assert.Equal(["Abstract", "Repeated"], Titles(index.Search("binding", Now)));
	}

	[Fact]
	public void Search_RequiresEveryWord()
	{
		var index = SearchIndex.Build(
			[
				Post("Uno Platform navigation"),
				Post("Uno Platform theming"),
				Post("WinUI navigation"),
			],
			[]);

		Assert.Equal(["Uno Platform navigation"], Titles(index.Search("uno navigation", Now)));
	}

	[Fact]
	public void Search_MatchesWordsAcrossDifferentFields()
	{
		var index = SearchIndex.Build([Post("Theming", keywords: ["Uno Platform"], body: "Dark mode arrives.")], []);

		Assert.Single(index.Search("uno dark theming", Now).Hits);
	}

	[Theory]
	[InlineData("nav")]
	[InlineData("n")]
	[InlineData("uno nav")]
	public void Search_MatchesPrefixesForSearchAsYouType(string query)
	{
		var index = SearchIndex.Build([Post("Uno Platform navigation"), Post("Other")], []);

		Assert.Equal(["Uno Platform navigation"], Titles(index.Search(query, Now)));
	}

	[Fact]
	public void Search_RanksAWholeWordAboveAPrefixMatch()
	{
		var index = SearchIndex.Build([Post("Binding tricks"), Post("Bind it")], []);

		Assert.Equal(["Bind it", "Binding tricks"], Titles(index.Search("bind", Now)));
	}

	[Fact]
	public void Search_ARareLongerWordDoesNotOutrankTheExactOne()
	{
		var index = SearchIndex.Build(
			[
				Post("WinUI tips", keywords: ["WinUI"]),
				Post("Something else", keywords: ["WinUI"], body: "Mentions winuiex once."),
				Post("Third", keywords: ["WinUI"]),
			],
			[]);

		Assert.Equal("WinUI tips", index.Search("winui", Now).Hits[0].Document.Title);
	}

	[Fact]
	public void Search_WeighsRareWordsAboveCommonOnes()
	{
		var index = SearchIndex.Build(
			[
				Post("Common rare", published: Now.AddDays(-9)),
				Post("Common", body: "rare", published: Now.AddDays(-1)),
				Post("Rare", body: "common", published: Now.AddDays(-2)),
				Post("Common again"),
				Post("Common thrice"),
			],
			[]);

		Assert.Equal(["Common rare", "Rare", "Common"], Titles(index.Search("common rare", Now)));
	}

	[Theory]
	[InlineData("ČESKY")]
	[InlineData("cesky")]
	[InlineData("česky")]
	public void Search_IgnoresCaseAndDiacritics(string query)
	{
		var index = SearchIndex.Build([Post("Píšeme česky")], []);

		Assert.Single(index.Search(query, Now).Hits);
	}

	[Theory]
	[InlineData("navigtion")]
	[InlineData("navigaiton")]
	[InlineData("navigationn")]
	public void Search_ToleratesOneTypoInLongerWords(string query)
	{
		var index = SearchIndex.Build([Post("Navigation basics"), Post("Other")], []);

		var result = index.Search(query, Now);

		Assert.Equal(["Navigation basics"], Titles(result));
		Assert.True(Assert.Single(result.Terms).IsFuzzy);
	}

	[Fact]
	public void Search_DoesNotGuessTyposInShortWords()
	{
		var index = SearchIndex.Build([Post("Uno Platform")], []);

		Assert.Empty(index.Search("unp", Now).Hits);
	}

	[Fact]
	public void Search_DoesNotGoFuzzyWhenTheWordExists()
	{
		var index = SearchIndex.Build([Post("Pages"), Post("Paged")], []);

		var result = index.Search("pages", Now);

		Assert.Equal(["Pages"], Titles(result));
		Assert.False(result.Terms[0].IsFuzzy);
	}

	[Fact]
	public void Search_HidesScheduledPostsUntilTheirDate()
	{
		var index = SearchIndex.Build(
			[
				Post("Live scoop", published: Now.AddDays(-1)),
				Post("Future scoop", published: Now.AddHours(1)),
			],
			[]);

		Assert.Equal(["Live scoop"], Titles(index.Search("scoop", Now)));
		Assert.Equal(1, index.Search("scoop", Now).TotalCount);

		// No rebuild in between: the same index reveals the post once its time has come.
		Assert.Equal(["Future scoop", "Live scoop"], Titles(index.Search("scoop", Now.AddHours(2))));
	}

	[Fact]
	public void Search_BreaksTiesByNewestFirst()
	{
		var index = SearchIndex.Build(
			[
				Post("Older tips", published: Now.AddDays(-30)),
				Post("Newer tips", published: Now.AddDays(-1)),
			],
			[]);

		Assert.Equal(["Newer tips", "Older tips"], Titles(index.Search("tips", Now)));
	}

	[Fact]
	public void Search_PagesResultsAndReportsTheTotal()
	{
		var index = SearchIndex.Build(
			Enumerable.Range(1, 25).Select(i => Post($"Tips {i:00}", published: Now.AddDays(-i))),
			[]);

		var result = index.Search("tips", Now, skip: 20, take: 10);

		Assert.Equal(25, result.TotalCount);
		Assert.Equal(["Tips 21", "Tips 22", "Tips 23", "Tips 24", "Tips 25"], Titles(result));
	}

	[Fact]
	public void Search_ReportsWhereTheBodyFirstMatches()
	{
		const string body = "Intro words here. Then navigation appears, and navigation again.";
		var index = SearchIndex.Build([Post("Title", body: body), Post("Navigation in title only")], []);

		var hits = index.Search("navigation", Now).Hits;

		Assert.Equal(-1, hits.Single(hit => hit.Document.Title != "Title").BodyOffset);
		Assert.Equal(body.IndexOf("navigation", StringComparison.Ordinal), hits.Single(hit => hit.Document.Title == "Title").BodyOffset);
	}

	[Fact]
	public void Search_FindsAppsByNameAndDescription()
	{
		SearchDocument app = new()
		{
			Kind = SearchResultKind.App,
			Title = "Merry Countdown",
			Url = "/apps/merrycountdown",
			Abstract = "How many sleeps until Christmas?",
		};
		var index = SearchIndex.Build([app, Post("Unrelated")], []);

		Assert.Equal(["Merry Countdown"], Titles(index.Search("countdown", Now)));
		Assert.Equal(["Merry Countdown"], Titles(index.Search("christmas", Now)));
	}

	[Fact]
	public void ParseQuery_DropsStopWordsButKeepsTheLastWord()
	{
		Assert.Equal(["use", "uno"], SearchIndex.ParseQuery("How to use the Uno"));
		Assert.Equal(["state", "the"], SearchIndex.ParseQuery("state of the"));
		Assert.Equal(["the"], SearchIndex.ParseQuery("the"));
	}

	[Fact]
	public void ParseQuery_DropsDuplicatesAndCapsLengthAndWordCount()
	{
		Assert.Equal(["uno"], SearchIndex.ParseQuery("uno UNO Uno"));
		Assert.Equal(SearchIndex.MaxQueryTerms, SearchIndex.ParseQuery("b1 b2 b3 b4 b5 b6 b7 b8 b9 b10 b11").Count);
		Assert.Equal(["aaaa"], SearchIndex.ParseQuery(new string(' ', SearchIndex.MaxQueryLength - 4) + "aaaabbbb"));
	}

	[Fact]
	public void Search_ReturnsMatchingTagsAndCategoriesWithVisiblePostCounts()
	{
		var index = SearchIndex.Build(
			[],
			[
				new(SearchTopicKind.Tag, "Uno Platform", "uno-platform", [Now.AddDays(-3), Now.AddDays(-2), Now.AddDays(5)]),
				new(SearchTopicKind.Category, "Uno", "uno", [Now.AddDays(-1)]),
				new(SearchTopicKind.Tag, "WinUI", "winui", [Now.AddDays(-1)]),
				new(SearchTopicKind.Tag, "Unreleased", "unreleased", [Now.AddDays(1)]),
			]);

		var topics = index.Search("un", Now).Topics;

		Assert.Equal(2, topics.Count);
		Assert.Equal(("Uno Platform", 2, "/blog/tags/uno-platform"), (topics[0].Topic.DisplayName, topics[0].PostCount, topics[0].Topic.Url));
		Assert.Equal(("Uno", 1, "/blog/categories/uno"), (topics[1].Topic.DisplayName, topics[1].PostCount, topics[1].Topic.Url));
	}

	[Fact]
	public void Search_TopicsNeedEveryWordAndTolerateATypo()
	{
		var index = SearchIndex.Build(
			[],
			[
				new(SearchTopicKind.Tag, "Uno Platform", "uno-platform", [Now.AddDays(-1)]),
				new(SearchTopicKind.Tag, "Uno Toolkit", "uno-toolkit", [Now.AddDays(-1)]),
			]);

		Assert.Equal("Uno Platform", Assert.Single(index.Search("uno plat", Now).Topics).Topic.DisplayName);
		Assert.Equal("Uno Platform", Assert.Single(index.Search("platfrom", Now).Topics).Topic.DisplayName);
		Assert.Empty(index.Search("uno navigation", Now).Topics);
	}

	[Fact]
	public void Search_CapsTheNumberOfTopics()
	{
		var index = SearchIndex.Build(
			[],
			Enumerable.Range(1, 10).Select(i => new SearchTopicEntry(SearchTopicKind.Tag, $"Tag{i}", $"tag{i}", [Now.AddDays(-1)])));

		Assert.Equal(3, index.Search("tag", Now, maxTopics: 3).Topics.Count);
	}

	private static SearchDocument Post(
		string title,
		string @abstract = "",
		string body = "",
		string[]? keywords = null,
		DateTimeOffset? published = null) =>
		new()
		{
			Kind = SearchResultKind.Post,
			Id = Guid.NewGuid(),
			Title = title,
			Url = $"/blog/{title.ToLowerInvariant().Replace(' ', '-')}",
			Abstract = @abstract,
			Body = body,
			Keywords = keywords ?? [],
			PublishedDate = published ?? Now.AddDays(-7),
		};

	private static string[] Titles(SearchIndexResult result) => result.Hits.Select(hit => hit.Document.Title).ToArray();
}
