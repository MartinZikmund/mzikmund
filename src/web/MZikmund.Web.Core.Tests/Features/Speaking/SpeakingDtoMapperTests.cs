using MZikmund.Web.Core.Features.Speaking;

namespace MZikmund.Web.Core.Tests.Features.Speaking;

public class SpeakingDtoMapperTests
{
	private static readonly DateOnly Today = new(2026, 12, 10);

	[Fact]
	public void ToDto_KeepsTheSplitAndTheYearGroups()
	{
		SpeakingCatalog catalog = new()
		{
			Talks =
			[
				new() { Title = "Next", Event = "Future Conf", Date = new(2027, 2, 1), Topics = ["Uno Platform"] },
				new() { Title = "Last year", Event = "Old Conf", Date = new(2025, 5, 1), Topics = ["C#"] },
				new() { Title = "This year", Event = "Recent Conf", Date = new(2026, 3, 1), Topics = ["C#"] },
			],
		};

		var dto = SpeakingDtoMapper.ToDto(SpeakingOverviewBuilder.Build(catalog, Today, null));

		Assert.Equal("Next", Assert.Single(dto.Upcoming).Title);
		Assert.Equal([2026, 2025], dto.PastByYear.Select(year => year.Year));
		Assert.Equal("This year", Assert.Single(dto.PastByYear[0].Talks).Title);
		Assert.Equal(["C#", "Uno Platform"], dto.Topics.Select(topic => topic.Name));
		Assert.Equal(2, dto.Topics[0].Count);
		Assert.Equal("csharp", dto.Topics[0].Slug);
	}

	[Fact]
	public void ToDto_IgnoresTheTopicFilterSoTheAppGetsEveryTalk()
	{
		SpeakingCatalog catalog = new()
		{
			Talks =
			[
				new() { Title = "A", Event = "E", Date = new(2025, 1, 1), Topics = ["C#"] },
				new() { Title = "B", Event = "E", Date = new(2025, 2, 1), Topics = ["AI"] },
			],
		};

		var dto = SpeakingDtoMapper.ToDto(SpeakingOverviewBuilder.Build(catalog, Today, "csharp"));

		Assert.Equal(2, dto.PastByYear.Single().Talks.Count);
	}

	[Fact]
	public void ToDto_CopiesEveryTalkField()
	{
		Talk talk = new()
		{
			Event = "NDC Oslo",
			EventUrl = "https://ndcoslo.com",
			City = "Oslo",
			Country = "Norway",
			Date = new(2025, 6, 1),
			DateIsApproximate = true,
			Abstract = "Abstract",
			Topics = ["Uno Platform"],
			SlidesUrl = "https://example.test/slides",
			RecordingUrl = "https://example.test/video",
			CodeUrl = "https://example.test/code",
			Todo = "never sent",
		};

		var dto = SpeakingDtoMapper.ToDto(talk);

		Assert.Null(dto.Title);
		Assert.Equal("NDC Oslo", dto.DisplayTitle);
		Assert.Equal("Oslo, Norway", dto.Location);
		Assert.True(dto.DateIsApproximate);
		Assert.Equal(new DateOnly(2025, 6, 1), dto.Date);
		Assert.Equal("https://ndcoslo.com", dto.EventUrl);
		Assert.Equal("https://example.test/slides", dto.SlidesUrl);
		Assert.Equal("https://example.test/video", dto.RecordingUrl);
		Assert.Equal("https://example.test/code", dto.CodeUrl);
		Assert.Equal(["Uno Platform"], dto.Topics);
	}

	[Fact]
	public void ToDto_CopiesTheOfferedSessions()
	{
		SpeakingCatalog catalog = new()
		{
			Sessions = [new() { Title = "Workshop", Summary = "Hands on", IsWorkshop = true, Topics = ["XAML"] }],
		};

		var dto = SpeakingDtoMapper.ToDto(SpeakingOverviewBuilder.Build(catalog, Today, null));

		var session = Assert.Single(dto.Sessions);
		Assert.Equal("Workshop", session.Title);
		Assert.True(session.IsWorkshop);
		Assert.Equal(["XAML"], session.Topics);
	}
}
