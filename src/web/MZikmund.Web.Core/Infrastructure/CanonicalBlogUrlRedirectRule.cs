using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.Net.Http.Headers;
using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Core.Infrastructure;

/// <summary>
/// Permanently redirects non-canonical blog URLs (uppercase or trailing slash) to their canonical form.
/// Route name lookups are case-insensitive, so the lowercased URL resolves to the same content.
/// </summary>
public class CanonicalBlogUrlRedirectRule : IRule
{
	private static readonly PathString BlogPath = new("/blog");

	public void ApplyRule(RewriteContext context)
	{
		var request = context.HttpContext.Request;

		if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
		{
			return;
		}

		if (!request.Path.StartsWithSegments(BlogPath, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		var canonicalPath = CanonicalUrlBuilder.NormalizePath(request.Path);
		if (string.Equals(canonicalPath, request.Path.ToUriComponent(), StringComparison.Ordinal))
		{
			return;
		}

		var response = context.HttpContext.Response;
		response.StatusCode = (int)HttpStatusCode.MovedPermanently;
		response.Headers[HeaderNames.Location] = request.PathBase.ToUriComponent() + canonicalPath + request.QueryString.ToUriComponent();
		context.Result = RuleResult.EndResponse;
	}
}
