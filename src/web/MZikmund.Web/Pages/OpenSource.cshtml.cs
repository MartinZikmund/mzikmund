using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Core.Content.OpenSource;
using MZikmund.Web.Core.Services.OpenSource;

namespace MZikmund.Web.Pages;

public sealed record OpenSourceCardModel(OpenSourceProject Project, OpenSourceStats Stats);

public class OpenSourceModel : PageModel
{
	public const string MergedPullRequestsUrl = "https://github.com/unoplatform/uno/pulls?q=is%3Apr+author%3AMartinZikmund+is%3Amerged";

	private readonly IOpenSourceStatsService _statsService;

	public OpenSourceModel(IOpenSourceStatsService statsService)
	{
		_statsService = statsService;
	}

	public OpenSourceStats Stats { get; private set; } = OpenSourceStats.Fallback;

	public IEnumerable<OpenSourceProject> Libraries =>
		OpenSourceCatalog.Projects.Where(project => project.Kind == OpenSourceProjectKind.Library);

	public IEnumerable<OpenSourceProject> AppsAndResources =>
		OpenSourceCatalog.Projects.Where(project => project.Kind != OpenSourceProjectKind.Library);

	public async Task OnGetAsync(CancellationToken cancellationToken) =>
		Stats = await _statsService.GetStatsAsync(cancellationToken);

	public static string Format(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
}
