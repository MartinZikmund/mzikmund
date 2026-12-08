using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Pages.Apps;

public class IndexModel : PageModel
{
	public IReadOnlyList<AppInfo> Apps => AppCatalog.All;
}
