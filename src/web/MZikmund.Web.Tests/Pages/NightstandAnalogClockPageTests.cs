using MZikmund.Web.Apps;
using MZikmund.Web.Pages.Apps;

namespace MZikmund.Web.Tests.Pages;

public class NightstandAnalogClockPageTests
{
	[Fact]
	public void Page_ExposesItsCatalogEntry()
	{
		NightstandAnalogClockModel model = new();

		Assert.Same(AppCatalog.Find("NightstandAnalogClock"), model.App);
	}

	[Fact]
	public void CatalogEntry_PointsAtTheMicrosoftStoreListing()
	{
		var app = new NightstandAnalogClockModel().App;

		var link = Assert.Single(app.StoreLinks);
		Assert.Equal(AppStore.Microsoft, link.Store);
		Assert.EndsWith("/9WZDNCRFJTQ5", link.Url, StringComparison.OrdinalIgnoreCase);
		Assert.Equal(["Windows"], app.Platforms);
	}

	[Fact]
	public void CatalogEntry_HasAnIcon()
	{
		var app = new NightstandAnalogClockModel().App;

		Assert.Equal("~/apps/nightstandanalogclock/icon.png", app.IconPath);
	}
}
