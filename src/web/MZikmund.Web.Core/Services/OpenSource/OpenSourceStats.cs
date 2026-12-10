using MZikmund.Web.Core.Content.OpenSource;

namespace MZikmund.Web.Core.Services.OpenSource;

/// <param name="Stars">Stars per "owner/name", case-insensitive.</param>
/// <param name="NuGetDownloads">Total downloads per package id, case-insensitive.</param>
/// <param name="IsLive">True when every source answered on the latest refresh.</param>
/// <param name="UpdatedAt">When any source last answered; null if only the curated numbers are shown.</param>
public sealed record OpenSourceStats(
	IReadOnlyDictionary<string, int> Stars,
	int UnoMergedPullRequests,
	IReadOnlyDictionary<string, long> NuGetDownloads,
	bool IsLive,
	DateTimeOffset? UpdatedAt)
{
	public static OpenSourceStats Fallback { get; } = new(
		FallbackStars(),
		OpenSourceCatalog.UnoMergedPullRequestsFallback,
		FallbackDownloads(),
		false,
		null);

	public int StarsFor(OpenSourceProject project) =>
		Stars.TryGetValue(project.Repository, out var stars) ? stars : project.FallbackStars;

	public long DownloadsFor(NuGetPackageRef package) =>
		NuGetDownloads.TryGetValue(package.Id, out var downloads) ? downloads : package.FallbackDownloads;

	public long TotalNuGetDownloads => OpenSourceCatalog.AllPackages.Sum(DownloadsFor);

	internal static Dictionary<string, int> FallbackStars() =>
		OpenSourceCatalog.AllRepositories.ToDictionary(
			project => project.Repository,
			project => project.FallbackStars,
			StringComparer.OrdinalIgnoreCase);

	internal static Dictionary<string, long> FallbackDownloads() =>
		OpenSourceCatalog.AllPackages.ToDictionary(
			package => package.Id,
			package => package.FallbackDownloads,
			StringComparer.OrdinalIgnoreCase);
}
