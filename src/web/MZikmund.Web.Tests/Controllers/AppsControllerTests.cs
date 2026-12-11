using Microsoft.AspNetCore.Mvc;
using MZikmund.DataContracts.Apps;
using MZikmund.Web.Apps;
using MZikmund.Web.Controllers;

namespace MZikmund.Web.Tests.Controllers;

public class AppsControllerTests
{
	[Fact]
	public void GetApps_ListsTheCatalogInOrder()
	{
		var result = new AppsController().GetApps();

		var apps = Assert.IsAssignableFrom<IReadOnlyList<AppDto>>(Assert.IsType<OkObjectResult>(result.Result).Value);
		Assert.Equal(AppCatalog.All.Select(app => app.Slug), apps.Select(app => app.Slug));
	}

	[Fact]
	public void GetApps_IsCacheable()
	{
		var attribute = typeof(AppsController).GetMethod(nameof(AppsController.GetApps))!
			.GetCustomAttributes(typeof(ResponseCacheAttribute), false)
			.Cast<ResponseCacheAttribute>()
			.Single();

		Assert.True(attribute.Duration > 0);
		Assert.NotEqual(ResponseCacheLocation.None, attribute.Location);
	}

	[Fact]
	public void ToDto_MakesTheIconAndPageSiteRelative()
	{
		AppInfo app = new(
			Slug: "Stopwatch",
			Name: "Fluent Stopwatch",
			Tagline: "Laps.",
			AccentColor: "#8a3d9c",
			IconPath: "~/apps/stopwatch/icon.png",
			Platforms: ["Windows", "Web"],
			StoreLinks: [new(AppStore.Microsoft, "https://apps.microsoft.com/detail/x"), new(AppStore.Web, "https://fluentstopwatch.uno")],
			PrivacyPolicyPath: null,
			LiveDemo: new("https://fluentstopwatch.uno", DownloadSizeMb: 14));

		var dto = AppsController.ToDto(app);

		Assert.Equal("/apps/stopwatch/icon.png", dto.IconUrl);
		Assert.Equal("/Apps/Stopwatch", dto.PageUrl);
		Assert.Equal(["Windows", "Web"], dto.Platforms);
		Assert.Equal(new AppStoreLinkDto(AppStoreKind.Web, "https://fluentstopwatch.uno"), dto.StoreLinks[1]);
		Assert.Equal("https://fluentstopwatch.uno", dto.LiveDemoUrl);
	}

	[Fact]
	public void ToDto_WithoutAnIconOrDemo_LeavesThemOut()
	{
		AppInfo app = new("Plain", "Plain", "Plain.", "#000000", IconPath: null, Platforms: [], StoreLinks: [], PrivacyPolicyPath: null);

		var dto = AppsController.ToDto(app);

		Assert.Null(dto.IconUrl);
		Assert.Null(dto.LiveDemoUrl);
	}

	[Theory]
	[InlineData(AppStore.Microsoft, AppStoreKind.Microsoft)]
	[InlineData(AppStore.Apple, AppStoreKind.Apple)]
	[InlineData(AppStore.GooglePlay, AppStoreKind.GooglePlay)]
	[InlineData(AppStore.Web, AppStoreKind.Web)]
	public void ToDto_MapsEveryStore(AppStore store, AppStoreKind expected)
	{
		AppInfo app = new("A", "A", "A.", "#000000", null, [], [new(store, "https://example.test")], null);

		Assert.Equal(expected, AppsController.ToDto(app).StoreLinks[0].Store);
	}
}
