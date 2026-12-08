using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Pages.Apps;

public class NightstandAnalogClockModel : PageModel
{
	public AppInfo App { get; } = AppCatalog.Find("NightstandAnalogClock")!;

	public void OnGet()
	{
	}
}
