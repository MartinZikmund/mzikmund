using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;
using MZikmund.Web.Pages.Apps;

namespace MZikmund.Web.Tests.Pages;

public class AppsPagesTests
{
	[Fact]
	public void Catalog_SlugsAreUnique()
	{
		var slugs = AppCatalog.All.Select(app => app.Slug.ToUpperInvariant()).ToList();

		Assert.Equal(slugs.Count, slugs.Distinct().Count());
	}

	[Fact]
	public void Catalog_SlugsAreSafeRouteSegments()
	{
		Assert.All(AppCatalog.All, app => Assert.Matches("^[A-Za-z0-9]+$", app.Slug));
	}

	[Fact]
	public void Find_IgnoresCase()
	{
		var first = AppCatalog.All[0];

		Assert.Same(first, AppCatalog.Find(first.Slug.ToLowerInvariant()));
	}

	[Fact]
	public void Details_KnownSlug_RendersTheApp()
	{
		var first = AppCatalog.All[0];
		DetailsModel model = new();

		var result = model.OnGet(first.Slug);

		Assert.IsType<PageResult>(result);
		Assert.Same(first, model.App);
	}

	[Fact]
	public void Details_UnknownSlug_ReturnsNotFound()
	{
		DetailsModel model = new();

		var result = model.OnGet("NoSuchApp");

		Assert.IsType<NotFoundResult>(result);
	}
}
