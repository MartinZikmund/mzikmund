using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MZikmund.Web.Pages;

public record ColophonItem(string IconId, string Title, string Text, string[] Tags);

public class ColophonModel : PageModel
{
	public const string SourceUrl = "https://github.com/MartinZikmund/mzikmund";

	public IReadOnlyList<ColophonItem> Items { get; } =
	[
		new(
			"i-braces",
			"The engine room",
			"Everything on this page is served by ASP.NET Core on .NET 10, rendered with Razor Pages. Blog posts, categories, tags, comments and files are handled by MediatR commands and queries, one vertical slice per feature, so adding something rarely means touching more than one folder.",
			[".NET 10", "ASP.NET Core", "Razor Pages", "MediatR"]),
		new(
			"i-database",
			"Data",
			"Entity Framework Core talks to Azure SQL, and the migrations run themselves on startup. Posts have a draft, published and deleted state, and a published post with a future date is simply hidden until its time comes. No background job, no cron, no drama.",
			["EF Core", "Azure SQL"]),
		new(
			"i-markdown",
			"Writing",
			"Posts are written in Markdown and converted by Markdig. A content processor then optimizes images and tidies links before the HTML reaches you. Reading time is estimated from the same text.",
			["Markdig", "Markdown"]),
		new(
			"i-palette",
			"Design",
			"The look is Fluent Design translated to the web: design tokens as CSS custom properties, written in SCSS and compiled with Sass. No CSS framework is involved, just a small set of components and a lot of care about spacing and focus rings. Light and dark themes follow your system unless you pick one.",
			["Fluent Design", "SCSS", "CSS custom properties"]),
		new(
			"i-lightning-charge",
			"Scripts and assets",
			"The little interactivity there is (theme switching, the mobile menu, comments) is TypeScript bundled by esbuild. The icon sprite is generated from Bootstrap Icons by a build script, so only the icons actually used ship to you.",
			["TypeScript", "esbuild", "Bootstrap Icons"]),
		new(
			"i-fonts",
			"Type",
			"Text is set in Inter, and code in JetBrains Mono. Both are self-hosted as variable WOFF2 files, so reading a post never involves a request to a third-party font server.",
			["Inter", "JetBrains Mono"]),
		new(
			"i-cloud",
			"Hosting",
			"The site runs on Azure App Service and is deployed by GitHub Actions through a staging slot that gets swapped into production once it is healthy. Images and files live in Azure Blob Storage, served from cdn.mzikmund.dev behind Azure Front Door.",
			["Azure App Service", "Blob Storage", "Front Door", "GitHub Actions"]),
		new(
			"i-chat-left-text",
			"Comments and sign-in",
			"Readers sign in with Google, Apple or an email code through Supabase, which is used for identity only. Comments themselves live in my own database, and the web API validates your token before accepting a comment.",
			["Supabase", "JWT"]),
		new(
			"i-phone",
			"The companion app",
			"There is also a native app for this site, built with Uno Platform. It is WinUI and XAML with C# and MVVM, and the same code runs on Windows, Android, iOS, desktop and in the browser as WebAssembly.",
			["Uno Platform", "WinUI", "XAML", "WebAssembly"]),
		new(
			"i-gem",
			"The mark",
			"The MZ logo is called Facet: an M and a Z drawn as ribbons of blue gradient, with the Z casting a soft shadow over the M. It comes in a light and a dark variant, and the footer picks the right one for you.",
			["SVG", "Fluent"]),
	];
}
