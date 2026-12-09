namespace MZikmund.Web.Core.Content;

public sealed record SocialLink(string Name, string Url, string IconId, string Handle, string Description);

public static class SocialLinks
{
	public static IReadOnlyList<SocialLink> All { get; } = new SocialLink[]
	{
		new("GitHub", "https://github.com/MartinZikmund/", "i-github", "MartinZikmund", "Open-source work, Uno Platform and the source of this site"),
		new("LinkedIn", "https://www.linkedin.com/in/mzikmund/", "i-linkedin", "mzikmund", "Professional profile and freelance enquiries"),
		new("Bluesky", "https://bsky.app/profile/mzikmund.dev", "i-bluesky", "@mzikmund.dev", "Thoughts on .NET and building apps"),
		new("Mastodon", "https://dotnet.social/@mzikmund", "i-mastodon", "@mzikmund@dotnet.social", "The .NET community on the fediverse"),
		new("X", "https://x.com/mzikmunddev/", "i-twitter-x", "@mzikmunddev", "Short updates and conference notes"),
		new("YouTube", "https://www.youtube.com/@mzikmund", "i-youtube", "@mzikmund", "Videos about .NET, C# and Uno Platform"),
		new("Facebook", "https://facebook.com/mzikmunddev/", "i-facebook", "mzikmunddev", "New posts and videos as they come out"),
	};

	public static IReadOnlyList<string> Urls { get; } = All.Select(link => link.Url).ToArray();
}
