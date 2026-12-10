namespace MZikmund.Web.Core.Content.OpenSource;

/// <summary>
/// The curated projects on /open-source, with fallback numbers for when the APIs are down.
/// </summary>
public static class OpenSourceCatalog
{
	public static DateOnly FallbackCapturedOn { get; } = new(2026, 12, 10);

	public const string GitHubUser = "MartinZikmund";

	public const string NuGetOwner = "mzikmunddev";

	public const int UnoMergedPullRequestsFallback = 1631;

	public static OpenSourceProject Uno { get; } = new(
		"Uno Platform",
		"unoplatform/uno",
		"The open-source framework that takes one C# and XAML codebase to Windows, iOS, Android, macOS, Linux and the web.",
		OpenSourceProjectKind.Library,
		10144,
		[]);

	public static IReadOnlyList<OpenSourceProject> Projects { get; } = new OpenSourceProject[]
	{
		new(
			"WanaKana.NET",
			"MartinZikmund/WanaKana-net",
			"A .NET port of the WanaKana JavaScript library for converting between romaji, hiragana and katakana.",
			OpenSourceProjectKind.Library,
			9,
			[new("WanaKana-net", 77089)]),
		new(
			"WaniKaniApi.NET",
			"MartinZikmund/WaniKaniApi-net",
			"A .NET Standard client for the WaniKani API, for anyone building tools around learning Japanese kanji.",
			OpenSourceProjectKind.Library,
			2,
			[new("WaniKaniApi-net", 12340)]),
		new(
			"Uno.RevenueCat",
			"MartinZikmund/Uno.RevenueCat",
			"In-app purchases and subscriptions for Uno Platform apps on Android and iOS, wrapping the RevenueCat SDKs.",
			OpenSourceProjectKind.Library,
			1,
			[new("MZikmund.Uno.RevenueCat", 732)]),
		new(
			"Awesome Uno Platform",
			"MartinZikmund/awesome-uno-platform",
			"A curated list of libraries, samples, articles and videos for developers building cross-platform apps with Uno Platform.",
			OpenSourceProjectKind.Resource,
			81,
			[]),
		new(
			"Birdsky",
			"MartinZikmund/birdsky",
			"A cross-platform Bluesky client built with Uno Platform.",
			OpenSourceProjectKind.App,
			9,
			[]),
		new(
			"UnoDOOM",
			"MartinZikmund/UnoDoom",
			"DOOM on iOS, Android, macOS, Windows, Linux and WebAssembly from one Uno Platform codebase, with touch, keyboard and controller input.",
			OpenSourceProjectKind.App,
			7,
			[]),
		new(
			"mzikmund.dev",
			"MartinZikmund/mzikmund",
			"This website and its companion Uno Platform app. ASP.NET Core on the web, one shared codebase for the apps.",
			OpenSourceProjectKind.App,
			4,
			[]),
	};

	public static IEnumerable<OpenSourceProject> AllRepositories => Projects.Prepend(Uno);

	public static IEnumerable<NuGetPackageRef> AllPackages => Projects.SelectMany(project => project.Packages);
}
