using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MZikmund.Web.Infrastructure;

namespace MZikmund.Web.Tests.Infrastructure;

public class StatusCodePagesTests
{
	[Fact]
	public async Task EmptyNotFound_OnAPage_IsReExecutedThroughTheErrorPage()
	{
		// Arrange
		using var host = await StartHostAsync();
		using var client = host.GetTestClient();

		// Act
		var response = await client.GetAsync("/blog/missing-post");

		// Assert
		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		Assert.Equal("error page 404", await response.Content.ReadAsStringAsync());
	}

	[Fact]
	public async Task EmptyNotFound_OnTheApi_IsLeftAlone()
	{
		// Arrange
		using var host = await StartHostAsync();
		using var client = host.GetTestClient();

		// Act
		var response = await client.GetAsync("/api/v1/posts/missing");

		// Assert
		Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
		Assert.Equal("", await response.Content.ReadAsStringAsync());
	}

	private static async Task<IHost> StartHostAsync()
	{
		var host = new HostBuilder()
			.ConfigureWebHost(web => web
				.UseTestServer()
				.ConfigureServices(services => services.AddRouting())
				.Configure(app =>
				{
					app.UseSiteStatusCodePages();
					app.Run(context =>
					{
						if (context.Request.Path == SiteStatusCodePagesExtensions.ErrorPagePath)
						{
							return context.Response.WriteAsync($"error page {context.Request.Query["statusCode"]}");
						}

						context.Response.StatusCode = StatusCodes.Status404NotFound;
						return Task.CompletedTask;
					});
				}))
			.Build();
		await host.StartAsync();
		return host;
	}
}
