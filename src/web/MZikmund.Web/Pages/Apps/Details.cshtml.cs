using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Pages.Apps;

public class DetailsModel : PageModel
{
	public AppInfo App { get; private set; } = null!;

	public IActionResult OnGet(string slug)
	{
		if (AppCatalog.Find(slug) is not { } app)
		{
			return NotFound();
		}

		App = app;
		return Page();
	}
}
