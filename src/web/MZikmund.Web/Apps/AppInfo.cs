namespace MZikmund.Web.Apps;

public enum AppStore
{
	Microsoft,
	Apple,
	GooglePlay,
	Web,
}

public sealed record AppStoreLink(AppStore Store, string Url);

/// <summary>
/// An app shown in the Apps section.
/// </summary>
/// <param name="Slug">Route segment, e.g. <c>/Apps/{Slug}</c>.</param>
/// <param name="AccentColor">CSS color used for the app's card and fallback page.</param>
/// <param name="IconPath">App-relative icon path, or <c>null</c> for a monogram.</param>
public sealed record AppInfo(
	string Slug,
	string Name,
	string Tagline,
	string AccentColor,
	string? IconPath,
	IReadOnlyList<string> Platforms,
	IReadOnlyList<AppStoreLink> StoreLinks,
	string? PrivacyPolicyPath)
{
	public string PagePath => $"/Apps/{Slug}";

	public string Monogram => Name[..1].ToUpperInvariant();
}
