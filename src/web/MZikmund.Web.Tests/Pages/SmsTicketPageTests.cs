using MZikmund.Web.Apps;
using MZikmund.Web.Pages.Apps.SmsTicket;

namespace MZikmund.Web.Tests.Pages;

public class SmsTicketPageTests
{
	[Fact]
	public void Page_UsesTheCatalogEntry()
	{
		IndexModel model = new();

		Assert.Same(AppCatalog.Find(IndexModel.Slug), model.App);
		Assert.NotNull(model.App.IconPath);
	}

	[Fact]
	public void Page_LinksToGooglePlay()
	{
		IndexModel model = new();

		Assert.StartsWith("https://play.google.com/store/apps/details?id=", model.GooglePlayUrl);
	}

	[Fact]
	public void Page_ListsThirteenDistinctCities()
	{
		IndexModel model = new();

		Assert.Equal(13, model.Cities.Count);
		Assert.Equal(13, model.Cities.Select(city => city.Code).Distinct().Count());
	}
}
