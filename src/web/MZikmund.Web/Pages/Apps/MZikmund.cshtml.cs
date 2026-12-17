using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Pages.Apps;

public class MZikmundModel : PageModel
{
	public const string Slug = "MZikmund";

	public const string RepositoryUrl = "https://github.com/MartinZikmund/mzikmund";

	public AppInfo App { get; } = AppCatalog.Find(Slug)!;

	public string WebUrl => App.StoreLinks.First(link => link.Store == AppStore.Web).Url;

	public string MicrosoftStoreUrl => App.StoreLinks.First(link => link.Store == AppStore.Microsoft).Url;

	public void OnGet()
	{
	}
}
