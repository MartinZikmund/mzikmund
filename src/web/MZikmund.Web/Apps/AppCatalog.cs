namespace MZikmund.Web.Apps;

/// <summary>
/// The apps listed on /Apps. Each entry is its own block so per-app changes don't conflict.
/// </summary>
public static class AppCatalog
{
	public static IReadOnlyList<AppInfo> All { get; } =
	[
		new(
			Slug: "DailyPlants",
			Name: "Daily Plants",
			Tagline: "Track the whole plant foods you eat every day.",
			AccentColor: "#2e7d32",
			IconPath: null,
			Platforms: ["Windows", "Android", "iOS"],
			StoreLinks:
			[
				new(AppStore.Microsoft, "https://apps.microsoft.com/detail/9NKK3K501RZG"),
				new(AppStore.Apple, "https://apps.apple.com/app/daily-plants/id6759871366"),
				new(AppStore.GooglePlay, "https://play.google.com/store/apps/details?id=dev.mzikmund.dailyplants"),
			],
			PrivacyPolicyPath: "/Apps/DailyPlants/PrivacyPolicy"),

		new(
			Slug: "MerryCountdown",
			Name: "Merry Countdown",
			Tagline: "How many sleeps until Christmas? A cosy countdown, an advent calendar and a wish list for every kid.",
			AccentColor: "#c31f3d",
			IconPath: "~/apps/merrycountdown/icon.png",
			Platforms: ["Windows", "Android", "iOS"],
			StoreLinks:
			[
				new(AppStore.Microsoft, "https://apps.microsoft.com/detail/9PBWQ0DVQ3F3"),
				new(AppStore.GooglePlay, "https://play.google.com/store/apps/details?id=dev.mzikmund.merrycountdown"),
			],
			PrivacyPolicyPath: "/Apps/MerryCountdown/PrivacyPolicy"),

		new(
			Slug: "Awaitick",
			Name: "Awaitick",
			Tagline: "Count down to the moments you are waiting for.",
			AccentColor: "#5e35b1",
			IconPath: null,
			Platforms: [],
			StoreLinks: [],
			PrivacyPolicyPath: "/Apps/Awaitick/PrivacyPolicy"),

		new(
			Slug: "NightstandAnalogClock",
			Name: "Nightstand Analog Clock",
			Tagline: "A calm analog clock for your bedside.",
			AccentColor: "#37474f",
			IconPath: null,
			Platforms: [],
			StoreLinks: [],
			PrivacyPolicyPath: "/Apps/NightstandAnalogClock/PrivacyPolicy"),

		new(
			Slug: "SmsTicket",
			Name: "SMS Ticket",
			Tagline: "Buy public transport SMS tickets in a few taps.",
			AccentColor: "#0277bd",
			IconPath: null,
			Platforms: ["Android"],
			StoreLinks:
			[
				new(AppStore.GooglePlay, "https://play.google.com/store/apps/details?id=com.sphereline.smsticketandroid"),
			],
			PrivacyPolicyPath: "/Apps/SmsTicket/PrivacyPolicy"),

		new(
			Slug: "Stopwatch",
			Name: "Stopwatch",
			Tagline: "A simple, precise stopwatch with laps.",
			AccentColor: "#ef6c00",
			IconPath: null,
			Platforms: [],
			StoreLinks: [],
			PrivacyPolicyPath: "/Apps/Stopwatch/PrivacyPolicy"),
	];

	public static AppInfo? Find(string? slug) =>
		All.FirstOrDefault(app => string.Equals(app.Slug, slug, StringComparison.OrdinalIgnoreCase));
}
