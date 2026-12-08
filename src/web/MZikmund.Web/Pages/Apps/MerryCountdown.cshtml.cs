using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Pages.Apps;

public class MerryCountdownModel : PageModel
{
	public AppInfo App { get; } = AppCatalog.Find("MerryCountdown")!;

	/// <summary>
	/// Server-side guess for the hero sign; the page script refines it to the visitor's own date.
	/// </summary>
	public int Sleeps { get; private set; }

	public void OnGet() => Sleeps = SleepsUntilChristmas(DateOnly.FromDateTime(DateTime.UtcNow));

	public static int SleepsUntilChristmas(DateOnly today)
	{
		DateOnly christmas = new(today.Year, 12, 25);
		if (today > christmas)
		{
			christmas = christmas.AddYears(1);
		}

		return christmas.DayNumber - today.DayNumber;
	}
}
