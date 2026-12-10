namespace MZikmund.Web.Core.Content.OpenSource;

public enum OpenSourceProjectKind
{
	Library,
	App,
	Resource,
}

/// <param name="FallbackDownloads">Shown when NuGet cannot be reached.</param>
public sealed record NuGetPackageRef(string Id, long FallbackDownloads)
{
	public string Url => $"https://www.nuget.org/packages/{Id}";
}

/// <param name="Repository">GitHub "owner/name".</param>
/// <param name="FallbackStars">Shown when GitHub cannot be reached.</param>
public sealed record OpenSourceProject(
	string Name,
	string Repository,
	string Description,
	OpenSourceProjectKind Kind,
	int FallbackStars,
	IReadOnlyList<NuGetPackageRef> Packages)
{
	public string Url => $"https://github.com/{Repository}";
}
