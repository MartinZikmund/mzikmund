using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Pages.Apps.SmsTicket;

public class IndexModel : PageModel
{
	public const string Slug = "SmsTicket";

	public const string RepositoryUrl = "https://github.com/MartinZikmund/SmsTicket";

	public AppInfo App { get; } = AppCatalog.Find(Slug)!;

	public string? GooglePlayUrl => App.StoreLinks.FirstOrDefault(link => link.Store == AppStore.GooglePlay)?.Url;

	/// <summary>
	/// Supported cities with the badge codes the app shows, from the app's data/tickets.json.
	/// </summary>
	public IReadOnlyList<(string Code, string Name)> Cities { get; } =
	[
		("BR", "Brno"),
		("ČB", "České Budějovice"),
		("CH", "Cheb"),
		("HK", "Hradec Králové"),
		("LBC", "Liberec"),
		("OL", "Olomouc"),
		("OST", "Ostrava"),
		("PAR", "Pardubice"),
		("PIL", "Pilsen"),
		("PRG", "Prague"),
		("TB", "Tábor"),
		("ÚnL", "Ústí nad Labem"),
		("ZL,O", "Zlín and Otrokovice"),
	];

	public void OnGet()
	{
	}
}
