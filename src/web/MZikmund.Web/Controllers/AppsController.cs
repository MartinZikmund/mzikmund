using Microsoft.AspNetCore.Mvc;
using MZikmund.DataContracts.Apps;
using MZikmund.Web.Apps;

namespace MZikmund.Web.Controllers;

/// <summary>
/// The apps from the Apps section, for the companion app.
/// </summary>
[ApiController]
[Route("api/v1/apps")]
public class AppsController : ControllerBase
{
	// The catalog is compiled in, so its content only changes with a deployment.
	private static readonly IReadOnlyList<AppDto> Apps = AppCatalog.All.Select(ToDto).ToArray();

	/// <summary>
	/// Gets every app, in the order the website lists them.
	/// </summary>
	[HttpGet]
	[ProducesResponseType<IReadOnlyList<AppDto>>(StatusCodes.Status200OK)]
	[ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)]
	public ActionResult<IReadOnlyList<AppDto>> GetApps() => Ok(Apps);

	public static AppDto ToDto(AppInfo app) => new()
	{
		Slug = app.Slug,
		Name = app.Name,
		Tagline = app.Tagline,
		AccentColor = app.AccentColor,
		IconUrl = app.IconPath?.TrimStart('~'),
		PageUrl = app.PagePath,
		Platforms = app.Platforms,
		StoreLinks = app.StoreLinks.Select(link => new AppStoreLinkDto(ToKind(link.Store), link.Url)).ToArray(),
		LiveDemoUrl = app.LiveDemo?.Url,
	};

	private static AppStoreKind ToKind(AppStore store) => store switch
	{
		AppStore.Microsoft => AppStoreKind.Microsoft,
		AppStore.Apple => AppStoreKind.Apple,
		AppStore.GooglePlay => AppStoreKind.GooglePlay,
		AppStore.Web => AppStoreKind.Web,
		_ => throw new ArgumentOutOfRangeException(nameof(store), store, null),
	};
}
