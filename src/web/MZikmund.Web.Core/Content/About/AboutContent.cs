using System.Text.Json.Nodes;
using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Core.Content.About;

public sealed record TimelineEntry(string Period, string Title, string Organization, string? Description);

public sealed record SpeakingHighlight(string Event, string When);

/// <summary>
/// Facts for /about. Sources: LinkedIn, Sessionize and GitHub, checked on 2026-12-10.
/// </summary>
public static class AboutContent
{
	public const int MvpYears = 7;

	public const string ConferenceCount = "25+";

	public static IReadOnlyList<TimelineEntry> Timeline { get; } = new TimelineEntry[]
	{
		new("2020 – now", "Senior Lead Software Engineer", "Uno Platform", "Porting WinUI internals to C#, leading a team of developers and steering where the framework goes next. Now as a freelancer."),
		new("2017 – 2021", "Senior Advisor", "PwC", "Technical lead on cloud-based web and data services: the architecture, data-heavy .NET APIs on Azure and code reviews."),
		new("2014 – 2020", "Mobile and web service developer", "Hexagon", "Geospatial mobile apps and the cloud services behind them."),
		new("2013 – 2018", "Software Engineer, R&D", "CertiCon", "Mapping and robotics software in C#: a robot mission-control app, GPU-accelerated map rendering with Win2D and UWP apps from prototype to release."),
		new("2012 – 2019", "Software engineering studies", "Charles University, Prague", "A bachelor's in software systems, then a master's in software engineering. Microsoft Student Partner and Xamarin Student Partner along the way."),
		new("2009 – 2013", "Developer", "TonyGames", "Where it all started: my first paid work as a developer."),
	};

	public static IReadOnlyList<SpeakingHighlight> SpeakingHighlights { get; } = new SpeakingHighlight[]
	{
		new("NDC London, Oslo, Porto and Copenhagen", "2021 – 2023"),
		new("Techorama Belgium and Netherlands", "2022 – 2023"),
		new("WeAreDevelopers World Congress, Berlin", "2022, 2024"),
		new(".NET Conference Italia and .NET Conf Bulgaria", "2024"),
		// TODO(Martin): add the CodeMash year; it is not on Sessionize.
		new("CodeMash", ""),
		new("Swetugg Stockholm and .NET Day Switzerland", "2025"),
	};

	public static IReadOnlyList<string> KnowsAbout { get; } = new[]
	{
		".NET",
		"C#",
		"Uno Platform",
		"WinUI",
		"XAML",
		"Cross-platform app development",
		"ASP.NET Core",
	};

	/// <summary>
	/// A ProfilePage whose main entity is the site-wide Person, enriched with the about facts.
	/// </summary>
	public static JsonObject ProfilePage(string baseUrl, IEnumerable<string> sameAs)
	{
		var person = JsonLdBuilder.Person(baseUrl, sameAs);
		person.Remove("@context");
		person["description"] = "Prague-based freelance .NET engineer, Microsoft MVP, Uno Platform maintainer and conference speaker.";
		person["homeLocation"] = new JsonObject
		{
			["@type"] = "Place",
			["name"] = "Prague, Czechia",
		};
		person["alumniOf"] = new JsonObject
		{
			["@type"] = "CollegeOrUniversity",
			["name"] = "Charles University",
		};
		person["award"] = "Microsoft Most Valuable Professional (MVP), Developer Technologies";
		person["knowsAbout"] = new JsonArray(KnowsAbout.Select(topic => (JsonNode?)JsonValue.Create(topic)).ToArray());

		return new JsonObject
		{
			["@context"] = "https://schema.org",
			["@type"] = "ProfilePage",
			["url"] = baseUrl + "/about",
			["mainEntity"] = person,
		};
	}
}
