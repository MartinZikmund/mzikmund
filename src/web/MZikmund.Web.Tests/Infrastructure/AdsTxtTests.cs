using System.Text.Json;

namespace MZikmund.Web.Tests.Infrastructure;

public class AdsTxtTests
{
	private static readonly string WebRoot = FindWebProjectDirectory();

	[Theory]
	[InlineData("ads.txt")]
	[InlineData("app-ads.txt")]
	public void SellerFile_ListsThePublisherUsedByTheAdScript(string fileName)
	{
		using var settings = JsonDocument.Parse(
			File.ReadAllText(Path.Combine(WebRoot, "appsettings.json")),
			new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
		var client = settings.RootElement.GetProperty("Ads").GetProperty("Client").GetString() ?? "";

		var lines = File.ReadAllLines(Path.Combine(WebRoot, "wwwroot", fileName));

		Assert.StartsWith("ca-pub-", client);
		Assert.Contains($"google.com, {client["ca-".Length..]}, DIRECT, f08c47fec0942fa0", lines);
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
}
