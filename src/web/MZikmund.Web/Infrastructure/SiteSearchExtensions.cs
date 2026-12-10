using MZikmund.Web.Apps;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Infrastructure;

public static class SiteSearchExtensions
{
	/// <summary>
	/// Registers the in-memory search index and the background service that keeps it fresh.
	/// </summary>
	public static IServiceCollection AddSiteSearch(this IServiceCollection services)
	{
		services.AddSingleton(new SearchStaticContent(AppCatalog.All.Select(ToSearchEntry).ToArray()));
		services.AddSingleton<SearchIndexStore>();
		services.AddSingleton<ISearchIndexProvider>(provider => provider.GetRequiredService<SearchIndexStore>());
		services.AddHostedService<SearchIndexHostedService>();
		return services;
	}

	public static SearchStaticEntry ToSearchEntry(AppInfo app) =>
		new(app.Name, app.Tagline, app.PagePath.ToLowerInvariant(), app.Platforms);
}
