using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Apps;

public static class AppJsonLd
{
	/// <param name="isFree">Only true for apps whose page says they are free.</param>
	public static void AddApp(this JsonLdContext context, AppInfo app, string? baseUrl, string description, bool isFree = false)
	{
		if (baseUrl is null)
		{
			return;
		}

		var iconUrl = app.IconPath is null ? null : baseUrl + app.IconPath.TrimStart('~');
		context.Add(JsonLdBuilder.SoftwareApplication(
			baseUrl,
			app.Name,
			description,
			app.PagePath,
			app.Platforms,
			app.StoreLinks.Select(link => link.Url),
			iconUrl,
			isFree));
	}
}
