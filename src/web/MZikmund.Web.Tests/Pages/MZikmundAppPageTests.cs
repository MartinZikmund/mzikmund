using MZikmund.Web.Apps;
using MZikmund.Web.Pages.Apps;

namespace MZikmund.Web.Tests.Pages;

public class MZikmundAppPageTests
{
	private static AppInfo App => AppCatalog.Find(MZikmundModel.Slug)!;

	[Fact]
	public void Catalog_ListsTheApp()
	{
		Assert.NotNull(AppCatalog.Find(MZikmundModel.Slug));
		Assert.Equal("/Apps/MZikmund", App.PagePath);
	}

	[Fact]
	public void Page_UsesTheCatalogEntry()
	{
		MZikmundModel model = new();

		Assert.Same(App, model.App);
		Assert.Equal("https://mzikmund.app", model.WebUrl);
		Assert.Equal("https://apps.microsoft.com/detail/9WZDNCRFJTQP", model.MicrosoftStoreUrl);
	}

	[Fact]
	public void App_LinksToTheMicrosoftStoreAndItsWebVersion()
	{
		// Only the stores it's really in; a button for any other would be made up.
		Assert.Equal(
			[
				new AppStoreLink(AppStore.Microsoft, "https://apps.microsoft.com/detail/9WZDNCRFJTQP"),
				new AppStoreLink(AppStore.Web, "https://mzikmund.app"),
			],
			App.StoreLinks);
		Assert.Equal(["Windows", "Web"], App.Platforms);
	}

	[Fact]
	public void App_UsesTheSitePrivacyPolicy()
	{
		// The site policy has a section on the app, so there's no separate one.
		Assert.Equal("/Privacy", App.PrivacyPolicyPath);
	}

	[Fact]
	public void LiveDemo_RunsTheWebVersion()
	{
		Assert.NotNull(App.LiveDemo);
		Assert.Equal("https://mzikmund.app", App.LiveDemo.Url);
	}

	[Fact]
	public void LiveDemo_RendersTheLaunchTile()
	{
		var html = AppLiveDemoTile.Render(App, "/apps/mzikmund/icon.png");

		Assert.StartsWith("<figure class=\"demo-embed app-demo\" data-demo-src=\"https://mzikmund.app\"", html, StringComparison.Ordinal);
		Assert.Contains("--app-accent: #005fb8", html, StringComparison.Ordinal);
		Assert.Contains("<span>Launch MZikmund</span>", html, StringComparison.Ordinal);
		Assert.Contains("The app then downloads about 18 MB.", html, StringComparison.Ordinal);
	}

	[Fact]
	public void Icon_Exists()
	{
		var path = Path.Combine(FindWebRoot(), App.IconPath!.TrimStart('~', '/'));

		Assert.True(File.Exists(path), $"Missing icon at {path}");
	}

	private static string FindWebRoot()
	{
		for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
		{
			var candidate = Path.Combine(dir.FullName, "src", "web", "MZikmund.Web", "wwwroot");
			if (Directory.Exists(candidate))
			{
				return candidate;
			}
		}

		throw new DirectoryNotFoundException("Could not find the web project's wwwroot.");
	}
}
