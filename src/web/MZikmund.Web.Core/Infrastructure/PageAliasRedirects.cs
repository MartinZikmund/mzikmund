using System.Net;
using Microsoft.AspNetCore.Rewrite;

namespace MZikmund.Web.Core.Infrastructure;

/// <summary>Permanent redirects from URLs people guess (or older links use) to the real page.</summary>
public static class PageAliasRedirects
{
	public static RewriteOptions AddPageAliasRedirects(this RewriteOptions options) =>
		options.AddRedirect(@"(?i)^(?:talks|events|speaker)/?$", "speaking", (int)HttpStatusCode.MovedPermanently);
}
