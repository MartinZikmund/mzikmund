using Moq;
using MZikmund.Web.Core.Features.Speaking;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Core.Tests.Features.Speaking;

public class GetSpeakingOverviewHandlerTests
{
	[Fact]
	public async Task Handle_SplitsTalksAroundTheCurrentUtcDate()
	{
		SpeakingCatalog catalog = new()
		{
			Talks =
			[
				new() { Title = "Before", Event = "E", Date = new(2026, 12, 9), Topics = ["AI"] },
				new() { Title = "On the day", Event = "E", Date = new(2026, 12, 10), Topics = ["C#"] },
			],
		};
		Mock<ISpeakingCatalogSource> source = new();
		source.Setup(s => s.GetCatalogAsync(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
		Mock<IDateProvider> dateProvider = new();
		// 23:30 in UTC-5 is already 10 December in UTC.
		dateProvider.SetupGet(d => d.UtcNow).Returns(new DateTimeOffset(2026, 12, 9, 23, 30, 0, TimeSpan.FromHours(-5)));

		var overview = await new GetSpeakingOverviewHandler(source.Object, dateProvider.Object)
			.Handle(new GetSpeakingOverviewQuery("csharp"), CancellationToken.None);

		Assert.Equal("On the day", Assert.Single(overview.Upcoming).Title);
		Assert.Equal("Before", Assert.Single(Assert.Single(overview.PastByYear).Talks).Title);
		Assert.Empty(overview.VisiblePastByYear);
		Assert.Equal("csharp", overview.SelectedTopic?.Slug);
	}
}
