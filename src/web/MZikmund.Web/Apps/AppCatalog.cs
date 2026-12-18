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
			Tagline: "A calm, private checklist for Dr. Greger's Daily Dozen and Twenty-One Tweaks.",
			AccentColor: "#4c7a56",
			IconPath: "~/apps/dailyplants/icon.png",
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
				new(AppStore.Apple, "https://apps.apple.com/app/merry-countdown/id6839269145"),
				new(AppStore.GooglePlay, "https://play.google.com/store/apps/details?id=dev.mzikmund.merrycountdown"),
			],
			PrivacyPolicyPath: "/Apps/MerryCountdown/PrivacyPolicy"),

		new(
			Slug: "Awaitick",
			Name: "Awaitick",
			Tagline: "Live countdowns to the days you can't wait for, with photos, presets and reminders.",
			AccentColor: "#047ed6",
			IconPath: "~/apps/awaitick/icon.png",
			Platforms: ["Windows"],
			StoreLinks:
			[
				new(AppStore.Microsoft, "https://apps.microsoft.com/detail/9MTGZT3W80BC"),
			],
			PrivacyPolicyPath: "/Apps/Awaitick/PrivacyPolicy"),

		new(
			Slug: "NightstandAnalogClock",
			Name: "Nightstand Analog Clock",
			Tagline: "A big, simple analog clock for your bedside, with 59 photo backdrops.",
			AccentColor: "#8e2a1a",
			IconPath: "~/apps/nightstandanalogclock/icon.png",
			Platforms: ["Windows"],
			StoreLinks:
			[
				new(AppStore.Microsoft, "https://apps.microsoft.com/detail/9WZDNCRFJTQ5"),
			],
			PrivacyPolicyPath: "/Apps/NightstandAnalogClock/PrivacyPolicy"),

		new(
			Slug: "SmsTicket",
			Name: "SMS Ticket",
			Tagline: "Public transport SMS tickets for 13 Czech cities, ready to send in a few taps.",
			AccentColor: "#0472d8",
			IconPath: "~/apps/smsticket/icon.png",
			Platforms: ["Android"],
			StoreLinks:
			[
				new(AppStore.GooglePlay, "https://play.google.com/store/apps/details?id=com.sphereline.smsticketandroid"),
			],
			PrivacyPolicyPath: "/Apps/SmsTicket/PrivacyPolicy"),

		new(
			Slug: "Stopwatch",
			Name: "Fluent Stopwatch",
			Tagline: "A clean, modern stopwatch with laps, notes and several timers at once.",
			AccentColor: "#8a3d9c",
			IconPath: "~/apps/stopwatch/icon.png",
			Platforms: ["Windows", "Web"],
			StoreLinks:
			[
				new(AppStore.Microsoft, "https://apps.microsoft.com/detail/9PLK7B7QQFZ7"),
				new(AppStore.Web, "https://fluentstopwatch.uno"),
			],
			PrivacyPolicyPath: "/Apps/Stopwatch/PrivacyPolicy",
			LiveDemo: new("https://fluentstopwatch.uno", DownloadSizeMb: 14)),

		new(
			Slug: "MZikmund",
			Name: "MZikmund",
			Tagline: "This very website, as an app: the blog, the videos and the comments, built from the same repo.",
			AccentColor: "#005fb8",
			IconPath: "~/apps/mzikmund/icon.png",
			Platforms: ["Windows", "Web"],
			StoreLinks:
			[
				new(AppStore.Microsoft, "https://apps.microsoft.com/detail/9WZDNCRFJTQP"),
				new(AppStore.Web, "https://mzikmund.app"),
			],
			PrivacyPolicyPath: "/Privacy",
			LiveDemo: new("https://mzikmund.app", DownloadSizeMb: 18)),
	];

	public static AppInfo? Find(string? slug) =>
		All.FirstOrDefault(app => string.Equals(app.Slug, slug, StringComparison.OrdinalIgnoreCase));
}
