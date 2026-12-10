using MZikmund.Web.Core.Features.Speaking;

namespace MZikmund.Web.Core.Tests.Features.Speaking;

public class SpeakingOverviewBuilderTests
{
	private static readonly DateOnly Today = new(2026, 12, 10);

	private static readonly SpeakingCatalog Catalog = new()
	{
		Talks =
		[
			CreateTalk("Old Uno", "NDC Oslo 2021", new(2021, 11, 30), "Uno Platform", ".NET"),
			CreateTalk("Trivia", "Conf A 2025", new(2025, 2, 6), "C#"),
			CreateTalk("DOOM", "Conf B 2025", new(2025, 8, 29), "Software craft"),
			CreateTalk("Yesterday", "Conf C 2026", new(2026, 12, 9), "C#"),
			CreateTalk("Today", "Conf D 2026", new(2026, 12, 10), "Uno Platform"),
			CreateTalk("Next year", "Conf E 2027", new(2027, 3, 1), "C#", ".NET"),
			CreateTalk("Next week", "Conf F 2026", new(2026, 12, 17), "AI"),
		],
		Sessions = [new() { Title = "Offered" }],
	};

	[Fact]
	public void Build_PutsTodayAndLaterInUpcoming_SoonestFirst()
	{
		var overview = SpeakingOverviewBuilder.Build(Catalog, Today, null);

		Assert.Equal(["Today", "Next week", "Next year"], overview.Upcoming.Select(talk => talk.Title));
	}

	[Fact]
	public void Build_GroupsPastTalksByYear_NewestFirst()
	{
		var overview = SpeakingOverviewBuilder.Build(Catalog, Today, null);

		Assert.Equal([2026, 2025, 2021], overview.PastByYear.Select(year => year.Year));
		Assert.Equal(["Yesterday"], overview.PastByYear[0].Talks.Select(talk => talk.Title));
		Assert.Equal(["DOOM", "Trivia"], overview.PastByYear[1].Talks.Select(talk => talk.Title));
		Assert.Equal(7, overview.ShownTalks);
		Assert.Equal(7, overview.TotalTalks);
	}

	[Fact]
	public void Build_ListsTopicsByUseThenName()
	{
		var overview = SpeakingOverviewBuilder.Build(Catalog, Today, null);

		Assert.Equal(
			[("C#", "csharp", 3), (".NET", "dotnet", 2), ("Uno Platform", "uno-platform", 2), ("AI", "ai", 1), ("Software craft", "software-craft", 1)],
			overview.Topics.Select(topic => (topic.Name, topic.Slug, topic.Count)));
		Assert.Null(overview.SelectedTopic);
	}

	[Theory]
	[InlineData("csharp")]
	[InlineData("CSharp")]
	[InlineData(" csharp ")]
	public void Build_FiltersByTopicSlug(string slug)
	{
		var overview = SpeakingOverviewBuilder.Build(Catalog, Today, slug);

		Assert.Equal("C#", overview.SelectedTopic?.Name);
		Assert.Equal(["Next year"], overview.VisibleUpcoming.Select(talk => talk.Title));
		Assert.Equal([2026, 2025], overview.VisiblePastByYear.Select(year => year.Year));
		Assert.Equal(["Yesterday", "Trivia"], overview.VisiblePastByYear.SelectMany(year => year.Talks).Select(talk => talk.Title));
		Assert.Equal(3, overview.ShownTalks);
		Assert.Equal(7, overview.TotalTalks);
		Assert.Equal(5, overview.Topics.Count);
	}

	[Fact]
	public void Build_WithTopic_KeepsEveryTalkSoTheFilterCanBeSwitchedClientSide()
	{
		var overview = SpeakingOverviewBuilder.Build(Catalog, Today, "ai");

		Assert.Equal(3, overview.Upcoming.Count);
		Assert.Equal(3, overview.PastByYear.Count);
		Assert.True(overview.Matches(overview.Upcoming[1]));
		Assert.False(overview.Matches(overview.Upcoming[0]));
		Assert.Empty(overview.VisiblePastByYear);
	}

	[Theory]
	[InlineData("no-such-topic")]
	[InlineData("")]
	[InlineData(null)]
	public void Build_UnknownOrMissingTopic_ShowsEverything(string? slug)
	{
		var overview = SpeakingOverviewBuilder.Build(Catalog, Today, slug);

		Assert.Null(overview.SelectedTopic);
		Assert.Equal(7, overview.ShownTalks);
	}

	[Fact]
	public void Build_TopicNamesDifferingOnlyInCase_AreOneTopic()
	{
		SpeakingCatalog catalog = new()
		{
			Talks = [CreateTalk("A", "E", new(2024, 1, 1), "AI"), CreateTalk("B", "E", new(2024, 2, 1), "ai"), CreateTalk("C", "E", new(2024, 3, 1), "C#")],
		};

		var overview = SpeakingOverviewBuilder.Build(catalog, Today, "ai");

		Assert.Equal(2, overview.Topics.Single(topic => topic.Slug == "ai").Count);
		Assert.Equal(2, overview.ShownTalks);
	}

	[Fact]
	public void Build_PassesOfferedSessionsThrough() =>
		Assert.Equal("Offered", Assert.Single(SpeakingOverviewBuilder.Build(Catalog, Today, null).Sessions).Title);

	[Theory]
	[InlineData(".NET", "dotnet")]
	[InlineData("C#", "csharp")]
	[InlineData("Uno Platform", "uno-platform")]
	[InlineData("Windows App SDK", "windows-app-sdk")]
	[InlineData("  Open   source! ", "open-source")]
	public void ToSlug_MakesUrlFriendlyKeys(string topic, string expected) =>
		Assert.Equal(expected, SpeakingOverviewBuilder.ToSlug(topic));

	private static Talk CreateTalk(string title, string eventName, DateOnly date, params string[] topics) =>
		new() { Title = title, Event = eventName, Date = date, Topics = topics };
}
