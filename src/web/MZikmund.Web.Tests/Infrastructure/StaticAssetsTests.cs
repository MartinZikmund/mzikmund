using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using MZikmund.Web.Infrastructure;

namespace MZikmund.Web.Tests.Infrastructure;

public class StaticAssetsTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

	public StaticAssetsTests()
	{
		Directory.CreateDirectory(_root);
		File.WriteAllText(Path.Combine(_root, "site.css"), new string('a', 4000));
	}

	public void Dispose() => Directory.Delete(_root, true);

	[Fact]
	public async Task VersionedAsset_GetsOneYearImmutableCache()
	{
		using var host = await StartHostAsync();
		using var client = host.GetTestClient();

		var response = await client.GetAsync("/site.css?v=abc123");

		Assert.Equal("public, max-age=31536000, immutable", response.Headers.CacheControl?.ToString());
	}

	[Fact]
	public async Task UnversionedAsset_GetsShortCache()
	{
		using var host = await StartHostAsync();
		using var client = host.GetTestClient();

		var response = await client.GetAsync("/site.css");

		Assert.Equal("public, max-age=3600", response.Headers.CacheControl?.ToString());
	}

	[Theory]
	[InlineData("br")]
	[InlineData("gzip")]
	public async Task Css_IsCompressed(string encoding)
	{
		using var host = await StartHostAsync();
		var request = new HttpRequestMessage(HttpMethod.Get, "/site.css");
		request.Headers.AcceptEncoding.ParseAdd(encoding);

		var response = await host.GetTestServer().CreateClient().SendAsync(request);

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.Contains(encoding, response.Content.Headers.ContentEncoding);
	}

	[Fact]
	public async Task Html_IsCompressed()
	{
		using var host = await StartHostAsync();
		var request = new HttpRequestMessage(HttpMethod.Get, "/page");
		request.Headers.AcceptEncoding.ParseAdd("br");

		var response = await host.GetTestServer().CreateClient().SendAsync(request);

		Assert.Contains("br", response.Content.Headers.ContentEncoding);
	}

	private async Task<IHost> StartHostAsync()
	{
		var host = new HostBuilder()
			.ConfigureWebHost(web => web
				.UseTestServer()
				.ConfigureServices(services => services.AddSiteResponseCompression())
				.Configure(app =>
				{
					app.UseResponseCompression();
					app.UseSiteStaticFiles(new PhysicalFileProvider(_root));
					app.Run(context =>
					{
						context.Response.ContentType = "text/html; charset=utf-8";
						return context.Response.WriteAsync(new string('b', 4000));
					});
				}))
			.Build();
		await host.StartAsync();
		return host;
	}
}
