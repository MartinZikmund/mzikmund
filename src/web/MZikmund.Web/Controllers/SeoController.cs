using MediatR;
using Microsoft.AspNetCore.Mvc;
using MZikmund.Web.Apps;
using MZikmund.Web.Core.Features.LlmsTxt;
using MZikmund.Web.Core.Features.Sitemap;

namespace MZikmund.Web.Controllers;

[ApiController]
public class SeoController : ControllerBase
{
	private static readonly string[] StaticPaths =
	[
		"/videos",
		"/apps",
		.. AppCatalog.All.Select(app => $"/apps/{app.Slug}"),
		"/speaking",
		"/contact",
		"/colophon",
		"/privacy",
	];

	private readonly IMediator _mediator;

	public SeoController(IMediator mediator) => _mediator = mediator;

	[HttpGet("robots.txt")]
	public IActionResult Robots()
	{
		var baseUrl = Request.GetBaseUrl();
		var robots = $"""
			User-agent: *
			Allow: /
			Disallow: /api/
			Disallow: /blog/preview/
			Disallow: /embed/

			Sitemap: {baseUrl}/sitemap.xml
			""";

		return Content(robots, "text/plain; charset=utf-8");
	}

	[HttpGet("sitemap.xml")]
	public async Task<IActionResult> Sitemap()
	{
		var xml = await _mediator.Send(new GetSitemapQuery(Request.GetBaseUrl()!, StaticPaths));
		return Content(xml, "application/xml; charset=utf-8");
	}

	[HttpGet("llms.txt")]
	[ResponseCache(Duration = 3600)]
	public async Task<IActionResult> LlmsTxt()
	{
		var text = await _mediator.Send(new GetLlmsTxtQuery(Request.GetBaseUrl()!));
		return Content(text, "text/plain; charset=utf-8");
	}
}
