using System.Text.RegularExpressions;

namespace MZikmund.Web.Tests.Infrastructure;

public partial class AdsTxtTests
{
	private static readonly string WebRoot = FindWebProjectDirectory();

	[Theory]
	[InlineData("ads.txt")]
	[InlineData("app-ads.txt")]
	public void SellerFile_ListsThePublisherUsedByTheAdScript(string fileName)
	{
		var headScripts = File.ReadAllText(Path.Combine(WebRoot, "Pages", "Shared", "_HeadScriptsPartial.cshtml"));
		var publisher = PublisherPattern().Match(headScripts).Groups[1].Value;

		var lines = File.ReadAllLines(Path.Combine(WebRoot, "wwwroot", fileName));

		Assert.NotEmpty(publisher);
		Assert.Contains($"google.com, pub-{publisher}, DIRECT, f08c47fec0942fa0", lines);
	}

	private static string FindWebProjectDirectory()
	{
		var directory = new DirectoryInfo(AppContext.BaseDirectory);
		while (directory is not null)
		{
			var candidate = Path.Combine(directory.FullName, "src", "web", "MZikmund.Web");
			if (Directory.Exists(candidate))
			{
				return candidate;
			}

			directory = directory.Parent;
		}

		throw new DirectoryNotFoundException("Could not locate src/web/MZikmund.Web from the test output folder.");
	}

	[GeneratedRegex(@"client=ca-pub-(\d+)")]
	private static partial Regex PublisherPattern();
}
