using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Pages.Apps;

public class DailyPlantsModel : PageModel
{
	public AppInfo App { get; } = AppCatalog.Find("DailyPlants")!;

	public string? StoreUrl(AppStore store) =>
		App.StoreLinks.FirstOrDefault(link => link.Store == store)?.Url;
}
