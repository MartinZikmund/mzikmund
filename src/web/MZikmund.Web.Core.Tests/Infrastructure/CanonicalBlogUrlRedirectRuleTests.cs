using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using MZikmund.Web.Core.Infrastructure;

namespace MZikmund.Web.Core.Tests.Infrastructure;

public class CanonicalBlogUrlRedirectRuleTests
{
	[Theory]
	[InlineData("/Blog", "/blog")]
	[InlineData("/blog/", "/blog")]
	[InlineData("/Blog/winui-3-on-xbox/", "/blog/winui-3-on-xbox")]
	[InlineData("/Blog/winui-3-on-xbox", "/blog/winui-3-on-xbox")]
	[InlineData("/blog/WinUI-3-On-Xbox", "/blog/winui-3-on-xbox")]
	[InlineData("/BLOG/Tags/CSharp", "/blog/tags/csharp")]
	[InlineData("/Blog?pageNumber=2", "/blog?pageNumber=2")]
	[InlineData("/blog/winui-3-on-xbox/?comment=ABC", "/blog/winui-3-on-xbox?comment=ABC")]
	public async Task RedirectsNonCanonicalBlogUrl(string requestPath, string expectedLocation)
	{
		using var host = await CreateHostAsync();

		var response = await host.GetTestClient().GetAsync(requestPath);

		Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
		Assert.Equal(expectedLocation, response.Headers.Location!.OriginalString);
	}

	[Theory]
	[InlineData("/blog")]
	[InlineData("/blog/winui-3-on-xbox")]
	[InlineData("/blog?pageNumber=2")]
	[InlineData("/")]
	[InlineData("/Videos")]
	[InlineData("/Apps/Stopwatch/")]
	[InlineData("/apps/SomeApp/Icon.png")]
	[InlineData("/api/v1/posts/")]
	[InlineData("/rss")]
	[InlineData("/Blogging/Post/")]
	public async Task LeavesOtherUrlsAlone(string requestPath)
	{
		using var host = await CreateHostAsync();

		var response = await host.GetTestClient().GetAsync(requestPath);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	[Fact]
	public async Task DoesNotRedirectPost()
	{
		using var host = await CreateHostAsync();

		var response = await host.GetTestClient().PostAsync("/Blog/winui-3-on-xbox/", null);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	private static async Task<IHost> CreateHostAsync()
	{
		var host = new HostBuilder()
			.ConfigureWebHost(webHostBuilder =>
			{
				webHostBuilder
					.UseTestServer()
					.Configure(app =>
					{
						app.UseRewriter(new RewriteOptions().Add(new CanonicalBlogUrlRedirectRule()));
						app.Run(context =>
						{
							context.Response.StatusCode = StatusCodes.Status200OK;
							return Task.CompletedTask;
						});
					});
			}).Build();

		await host.StartAsync();
		return host;
	}
}
