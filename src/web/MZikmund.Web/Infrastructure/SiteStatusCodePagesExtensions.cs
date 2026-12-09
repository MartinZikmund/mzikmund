namespace MZikmund.Web.Infrastructure;

public static class SiteStatusCodePagesExtensions
{
	public const string ErrorPagePath = "/Error";

	/// <summary>
	/// Re-executes empty error responses (such as NotFound()) through the error page, so visitors
	/// get the site instead of the browser's blank page. API responses are left alone.
	/// </summary>
	public static IApplicationBuilder UseSiteStatusCodePages(this IApplicationBuilder app) =>
		app.UseWhen(
			context => !context.Request.Path.StartsWithSegments("/api"),
			branch => branch.UseStatusCodePagesWithReExecute(ErrorPagePath, "?statusCode={0}"));
}
