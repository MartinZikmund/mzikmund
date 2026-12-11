using System.Net;
using System.Text;
using MZikmund.Shared.Demos;

namespace MZikmund.Web.Apps;

/// <summary>
/// The launch tile for an app's <see cref="AppInfo.LiveDemo"/>: a splash screen in a window frame.
/// It is a <c>.demo-embed</c>, so DemoEmbeds.ts loads it exactly like a blog demo.
/// </summary>
public static class AppLiveDemoTile
{
	private const string Caption =
		"<span class=\"app-demo__caption\">"
		+ "<svg viewBox=\"0 0 10 10\"><path d=\"M0 5h10\" /></svg>"
		+ "<svg viewBox=\"0 0 10 10\"><rect x=\".5\" y=\".5\" width=\"9\" height=\"9\" rx=\"1.5\" /></svg>"
		+ "<svg viewBox=\"0 0 10 10\"><path d=\"M0 0l10 10M10 0L0 10\" /></svg>"
		+ "</span>";

	/// <param name="iconUrl">The resolved <see cref="AppInfo.IconPath"/>, or <c>null</c> for the monogram.</param>
	/// <returns>The tile, or an empty string when the app has no live demo.</returns>
	public static string Render(AppInfo app, string? iconUrl)
	{
		if (app.LiveDemo is not { } demo)
		{
			return "";
		}

		DemoEmbed embed = new(demo.Url, app.Name, app.Tagline, demo.Height, PassesTheme: false, demo.DownloadSizeMb);
		var name = Encode(app.Name);
		StringBuilder html = new();

		DemoShortcode.AppendFigureStart(html, embed, extraClass: "app-demo", extraStyle: $"--app-accent: {app.AccentColor}");
		html.Append("<div class=\"demo-embed__poster app-demo__poster\">")
			.Append("<div class=\"app-demo__titlebar\" aria-hidden=\"true\">");

		if (iconUrl is not null)
		{
			html.Append("<img src=\"").Append(Encode(iconUrl)).Append("\" alt=\"\" width=\"16\" height=\"16\" />");
		}

		html.Append("<span class=\"app-demo__window-title\">").Append(name).Append("</span>").Append(Caption).Append("</div>")
			.Append("<div class=\"app-demo__splash\">");

		if (iconUrl is not null)
		{
			html.Append("<img class=\"app-icon app-demo__icon\" src=\"").Append(Encode(iconUrl)).Append("\" alt=\"\" width=\"128\" height=\"128\" loading=\"lazy\" />");
		}
		else
		{
			html.Append("<span class=\"app-icon app-icon--monogram app-demo__icon\" aria-hidden=\"true\">").Append(Encode(app.Monogram)).Append("</span>");
		}

		html.Append("<p class=\"app-demo__name\">").Append(name).Append("</p>")
			.Append("<p class=\"app-demo__tagline\">").Append(Encode(app.Tagline)).Append("</p>")
			.Append("<div class=\"demo-embed__actions app-demo__actions\">");
		DemoShortcode.AppendRunButton(html, $"Launch {app.Name}", extraClass: "btn--lg");
		DemoShortcode.AppendOpenLink(html, demo.Url);
		html.Append("</div>")
			.Append("<p class=\"demo-embed__note\">").Append(Encode(DemoShortcode.SizeNote(demo.DownloadSizeMb, "app"))).Append("</p>")
			.Append("</div></div></figure>");
		return html.ToString();
	}

	private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
