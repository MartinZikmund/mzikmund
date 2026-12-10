using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Hosting;
using MZikmund.Web.Core.Infrastructure;

namespace MZikmund.Web.Core.Tests.Infrastructure;

public class PageAliasRedirectsTests
{
	[Theory]
	[InlineData("/talks", "/speaking")]
	[InlineData("/talks/", "/speaking")]
	[InlineData("/Talks", "/speaking")]
	[InlineData("/events", "/speaking")]
	[InlineData("/speaker", "/speaking")]
	[InlineData("/talks?topic=csharp", "/speaking?topic=csharp")]
	public async Task Alias_RedirectsPermanentlyToSpeaking(string path, string expectedLocation)
	{
		using var host = await StartHostAsync();

		var response = await host.GetTestServer().CreateClient().GetAsync(path);

		Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
		Assert.Equal(expectedLocation, response.Headers.Location!.OriginalString);
	}

	[Theory]
	[InlineData("/speaking")]
	[InlineData("/talks/some-talk")]
	[InlineData("/blog/talks")]
	public async Task OtherPaths_AreLeftAlone(string path)
	{
		using var host = await StartHostAsync();

		var response = await host.GetTestServer().CreateClient().GetAsync(path);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	private static async Task<IHost> StartHostAsync()
	{
		var host = new HostBuilder()
			.ConfigureWebHost(webHost => webHost
				.UseTestServer()
				.Configure(app =>
				{
					app.UseRewriter(new RewriteOptions().AddPageAliasRedirects());
					app.Run(context => context.Response.WriteAsync("page"));
				}))
			.Build();
		await host.StartAsync();
		return host;
	}
}
