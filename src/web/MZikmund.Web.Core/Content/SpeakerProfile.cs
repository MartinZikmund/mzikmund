namespace MZikmund.Web.Core.Content;

public sealed record Headshot(string Label, string Path, int Width, int Height);

/// <summary>The organiser kit: bios and photos conference organisers can copy into their programme.</summary>
public static class SpeakerProfile
{
	public const string Name = "Martin Zikmund";

	public const string ShortBio =
		"Martin Zikmund is a freelance .NET engineer from Prague, a Microsoft MVP and a maintainer of the open-source " +
		"Uno Platform. He builds cross-platform apps in C# and XAML, speaks at conferences such as NDC and Techorama, " +
		"and shares what he learns on his blog and YouTube channel.";

	public const string LongBio =
		"Martin Zikmund is a freelance .NET engineer based in Prague, Czechia, and a Microsoft MVP in Developer " +
		"Technologies. He specializes in cross-platform application development and is a long-time contributor to and " +
		"maintainer of Uno Platform, the open-source framework that takes C# and XAML apps to Windows, Android, iOS, " +
		"macOS, Linux and the web. Martin speaks at developer conferences across Europe and beyond, including NDC, " +
		"Techorama, WeAreDevelopers World Congress and .NET Developer Conference, on topics ranging from cross-platform " +
		".NET and modern C# to bringing AI into apps and staying focused in a noisy world. He writes about .NET on his " +
		"blog at mzikmund.dev and records videos for his YouTube channel. Away from the keyboard, you will find him " +
		"sport climbing, geocaching, reading, gaming on Xbox or building LEGO as an avid AFOL.";

	// TODO: Martin to supply high-res headshots (e.g. 2000px square and portrait, light background) under wwwroot/img/speaking/.
	public static IReadOnlyList<Headshot> Headshots { get; } = new Headshot[]
	{
		new("Square headshot", "/img/martin-zikmund.jpg", 256, 256),
	};
}
