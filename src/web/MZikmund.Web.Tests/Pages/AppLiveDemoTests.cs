using MZikmund.Web.Apps;

namespace MZikmund.Web.Tests.Pages;

public class AppLiveDemoTests
{
	private static AppInfo Stopwatch => AppCatalog.Find("Stopwatch")!;

	[Fact]
	public void Stopwatch_HasALiveDemoOfItsWebVersion()
	{
		var web = Stopwatch.StoreLinks.Single(link => link.Store == AppStore.Web);

		Assert.NotNull(Stopwatch.LiveDemo);
		Assert.Equal(web.Url, Stopwatch.LiveDemo.Url);
	}

	[Fact]
	public void Stopwatch_RendersTheClickToLoadPoster()
	{
		var html = AppLiveDemoTile.Render(Stopwatch, "/apps/stopwatch/icon.png");

		Assert.StartsWith("<figure class=\"demo-embed app-demo\" data-demo-src=\"https://fluentstopwatch.uno\"", html, StringComparison.Ordinal);
		Assert.Contains("data-demo-title=\"Fluent Stopwatch\"", html, StringComparison.Ordinal);
		Assert.Contains("--app-accent: #8a3d9c", html, StringComparison.Ordinal);
		Assert.Contains("class=\"demo-embed__poster app-demo__poster\"", html, StringComparison.Ordinal);
		Assert.Contains("demo-embed__run\" hidden>", html, StringComparison.Ordinal);
		Assert.Contains("<span>Launch Fluent Stopwatch</span>", html, StringComparison.Ordinal);
		Assert.Contains("class=\"btn btn--standard demo-embed__open\" href=\"https://fluentstopwatch.uno\"", html, StringComparison.Ordinal);
		Assert.Contains("src=\"/apps/stopwatch/icon.png\"", html, StringComparison.Ordinal);
		Assert.Contains(Stopwatch.Tagline, html, StringComparison.Ordinal);
		Assert.EndsWith("</figure>", html, StringComparison.Ordinal);
	}

	[Fact]
	public void Stopwatch_StatesTheDownloadSize()
	{
		var html = AppLiveDemoTile.Render(Stopwatch, null);

		Assert.Contains("The app then downloads about 14 MB.", html, StringComparison.Ordinal);
	}

	[Fact]
	public void AppsWithoutAWebVersion_RenderNothing()
	{
		var withoutWeb = AppCatalog.All.Where(app => !app.StoreLinks.Any(link => link.Store == AppStore.Web)).ToList();

		Assert.NotEmpty(withoutWeb);
		Assert.All(withoutWeb, app =>
		{
			Assert.Null(app.LiveDemo);
			Assert.Equal("", AppLiveDemoTile.Render(app, "/icon.png"));
		});
	}

	[Fact]
	public void LiveDemos_AreHttps()
	{
		Assert.All(
			AppCatalog.All.Where(app => app.LiveDemo is not null),
			app => Assert.StartsWith("https://", app.LiveDemo!.Url, StringComparison.Ordinal));
	}

	[Fact]
	public void MissingIcon_FallsBackToTheMonogram()
	{
		var html = AppLiveDemoTile.Render(Stopwatch with { IconPath = null }, null);

		Assert.DoesNotContain("<img", html, StringComparison.Ordinal);
		Assert.Contains(">F</span>", html, StringComparison.Ordinal);
	}

	[Fact]
	public void TextIsHtmlEncoded()
	{
		var app = Stopwatch with { Name = "<b>Odd</b>", Tagline = "a & b" };

		var html = AppLiveDemoTile.Render(app, null);

		Assert.DoesNotContain("<b>", html, StringComparison.Ordinal);
		Assert.Contains("&lt;b&gt;Odd&lt;/b&gt;", html, StringComparison.Ordinal);
		Assert.Contains("a &amp; b", html, StringComparison.Ordinal);
	}
}
