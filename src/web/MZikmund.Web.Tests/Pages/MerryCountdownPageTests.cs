using MZikmund.Web.Apps;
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

	[Fact]
	public void App_LinksToAllThreeStores()
	{
		MerryCountdownModel model = new();

		Assert.Equal(
			[
				new AppStoreLink(AppStore.Microsoft, "https://apps.microsoft.com/detail/9PBWQ0DVQ3F3"),
				new AppStoreLink(AppStore.Apple, "https://apps.apple.com/app/merry-countdown/id6839269145"),
				new AppStoreLink(AppStore.GooglePlay, "https://play.google.com/store/apps/details?id=dev.mzikmund.merrycountdown"),
			],
			model.App.StoreLinks);
	}
}
