using System.Text.RegularExpressions;

namespace MZikmund.Web.Tests.Pages;

public partial class InsecureLinkTests
{
	[Fact]
	public void RazorViews_DoNotLinkOverPlainHttp()
	{
		var pagesDirectory = Path.Combine(FindRepositoryRoot(), "src", "web", "MZikmund.Web", "Pages");

		var offenders = Directory
			.EnumerateFiles(pagesDirectory, "*.cshtml", SearchOption.AllDirectories)
			.SelectMany(file => InsecureLinkRegex()
				.Matches(File.ReadAllText(file))
				.Select(match => $"{Path.GetRelativePath(pagesDirectory, file)}: {match.Value}"))
			.ToList();

		Assert.Empty(offenders);
	}

	private static string FindRepositoryRoot()
	{
		var directory = new DirectoryInfo(AppContext.BaseDirectory);
		while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "MZikmund.slnx")))
		{
			directory = directory.Parent;
		}

		return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
	}

	[GeneratedRegex(@"(?:href|src)=""http://(?!localhost)[^""]*""", RegexOptions.IgnoreCase)]
	private static partial Regex InsecureLinkRegex();
}
