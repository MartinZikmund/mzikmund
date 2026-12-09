using MZikmund.Web.Core.Content;

namespace MZikmund.Web.Core.Tests.Content;

public class SocialLinksTests
{
	[Fact]
	public void IncludesLinkedInBlueskyAndMastodon()
	{
		var names = SocialLinks.All.Select(l => l.Name).ToList();

		Assert.Contains("LinkedIn", names);
		Assert.Contains("Bluesky", names);
		Assert.Contains("Mastodon", names);
	}

	[Fact]
	public void AllLinksAreAbsoluteHttpsAndUnique()
	{
		foreach (var link in SocialLinks.All)
		{
			Assert.True(Uri.TryCreate(link.Url, UriKind.Absolute, out var uri));
			Assert.Equal(Uri.UriSchemeHttps, uri!.Scheme);
		}

		Assert.Equal(SocialLinks.All.Count, SocialLinks.All.Select(l => l.Url).Distinct().Count());
	}

	[Fact]
	public void EveryLinkIsRenderedWithRelMe()
	{
		var webRoot = FindWebProjectDirectory();
		var templates = new[] { "Pages/Shared/_Layout.cshtml", "Pages/Contact.cshtml" };

		foreach (var template in templates)
		{
			var source = File.ReadAllText(Path.Combine(webRoot, template));
			Assert.Contains("SocialLinks.All", source);
			Assert.Contains("rel=\"me noopener\"", source);
		}

		var head = File.ReadAllText(Path.Combine(webRoot, "Pages/Shared/_HeadLinksPartial.cshtml"));
		Assert.Contains("<link rel=\"me\" href=\"@link.Url\">", head);
	}

	private static string FindWebProjectDirectory()
	{
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir is not null)
		{
			var candidate = Path.Combine(dir.FullName, "MZikmund.Web", "Pages");
			if (Directory.Exists(candidate))
			{
				return Path.Combine(dir.FullName, "MZikmund.Web");
			}

			dir = dir.Parent;
		}

		throw new DirectoryNotFoundException("MZikmund.Web project folder not found.");
	}
}
