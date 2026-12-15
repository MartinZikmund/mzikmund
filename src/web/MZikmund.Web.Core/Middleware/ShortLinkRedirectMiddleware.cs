using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Features.ShortLinks;

namespace MZikmund.Web.Core.Middleware;

/// <summary>
/// Answers every request to the short-link domain with a redirect: a slug goes to its target,
/// the bare domain to the site, anything unknown to the site's "link not found" page.
/// Requests to any other host pass through untouched.
/// </summary>
public class ShortLinkRedirectMiddleware
{
	public const string NotFoundPath = "/link-not-found";

	private const string ForwardedHostHeader = "X-Forwarded-Host";

	private readonly RequestDelegate _next;
	private readonly ShortLinksOptions _options;
	private readonly string _siteUrl;

	public ShortLinkRedirectMiddleware(
		RequestDelegate next,
		IOptions<ShortLinksOptions> options,
		ISiteConfiguration siteConfiguration)
	{
		_next = next;
		_options = options.Value;
		_siteUrl = siteConfiguration.General.Url.GetLeftPart(UriPartial.Authority);
	}

	public async Task Invoke(HttpContext context, IMediator mediator)
	{
		if (!_options.IsShortHost(GetHost(context.Request)))
		{
			await _next(context);
			return;
		}

		var request = context.Request;
		var isGet = HttpMethods.IsGet(request.Method);
		if (!isGet && !HttpMethods.IsHead(request.Method))
		{
			context.Response.StatusCode = StatusCodes.Status405MethodNotAllowed;
			context.Response.Headers["Allow"] = "GET, HEAD";
			return;
		}

		var path = (request.Path.Value ?? "").Trim('/');
		if (path.Length == 0)
		{
			// Temporary on purpose: the bare domain may get a page of its own one day.
			context.Response.Redirect(_siteUrl + "/");
			return;
		}

		var slug = ShortLinkRules.NormalizeSlug(path);
		var destination = ShortLinkRules.IsValidSlug(slug)
			? await mediator.Send(new FollowShortLinkCommand(slug, request.QueryString.Value ?? "", isGet), context.RequestAborted)
			: null;

		if (destination is null)
		{
			context.Response.Redirect($"{_siteUrl}{NotFoundPath}?slug={Uri.EscapeDataString(path)}");
			return;
		}

		context.Response.Redirect(destination.Url, destination.IsPermanent);
	}

	// Front Door may call the app with the origin's host name and pass the public one along.
	private static string? GetHost(HttpRequest request)
	{
		var forwarded = request.Headers[ForwardedHostHeader].ToString();
		if (forwarded.Length == 0)
		{
			return request.Host.Host;
		}

		var first = forwarded.Split(',')[0].Trim();
		return HostString.FromUriComponent(first).Host;
	}
}
