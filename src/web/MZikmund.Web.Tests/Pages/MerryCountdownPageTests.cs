using MZikmund.Web.Pages.Apps;

namespace MZikmund.Web.Tests.Pages;

public class MerryCountdownPageTests
{
	[Theory]
	[InlineData(2026, 12, 8, 17)]
	[InlineData(2026, 12, 24, 1)]
	[InlineData(2026, 12, 25, 0)]
	[InlineData(2026, 12, 26, 364)]
	[InlineData(2027, 1, 1, 358)]
	public void SleepsUntilChristmas_CountsNightsToTheNextChristmasDay(int year, int month, int day, int expected)
	{
		var sleeps = MerryCountdownModel.SleepsUntilChristmas(new DateOnly(year, month, day));

		Assert.Equal(expected, sleeps);
	}

	[Fact]
	public void Page_UsesTheCatalogEntryWithStoreLinks()
	{
		MerryCountdownModel model = new();

		Assert.Equal("Merry Countdown", model.App.Name);
		Assert.NotEmpty(model.App.StoreLinks);
		Assert.NotNull(model.App.IconPath);
	}
}
