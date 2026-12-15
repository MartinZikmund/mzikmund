using System.Net;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using MZikmund.Web.Configuration;
using MZikmund.Web.Configuration.ConfigSections;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Core.Middleware;

namespace MZikmund.Web.Core.Tests.Infrastructure;

public class ShortLinkRedirectMiddlewareTests
{
	private readonly Mock<IMediator> _mediator = new();

	[Theory]
	[InlineData("/")]
	[InlineData("")]
	public async Task BareShortDomain_RedirectsToTheSite(string path)
	{
		using var host = await StartHostAsync();

		var response = await SendAsync(host, "mzik.dev", path);

		Assert.Equal(HttpStatusCode.Found, response.StatusCode);
		Assert.Equal("https://mzikmund.dev/", response.Headers.Location!.OriginalString);
	}

	[Theory]
	[InlineData(true, HttpStatusCode.MovedPermanently)]
	[InlineData(false, HttpStatusCode.Found)]
	public async Task KnownSlug_RedirectsWithTheLinksStatus(bool isPermanent, HttpStatusCode expected)
	{
		_mediator
			.Setup(m => m.Send(new FollowShortLinkCommand("uno", "?utm=x", true), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLinkDestination("https://github.com/unoplatform/uno?utm=x", isPermanent));
		using var host = await StartHostAsync();

		var response = await SendAsync(host, "mzik.dev", "/uno?utm=x");

		Assert.Equal(expected, response.StatusCode);
		Assert.Equal("https://github.com/unoplatform/uno?utm=x", response.Headers.Location!.OriginalString);
	}

	[Theory]
	[InlineData("/UNO")]
	[InlineData("/uno/")]
	public async Task Slug_IsNormalizedBeforeLookup(string path)
	{
		_mediator
			.Setup(m => m.Send(new FollowShortLinkCommand("uno", "", true), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLinkDestination("https://example.com/", false));
		using var host = await StartHostAsync();

		var response = await SendAsync(host, "mzik.dev", path);

		Assert.Equal("https://example.com/", response.Headers.Location!.OriginalString);
	}

	[Theory]
	[InlineData("www.mzik.dev")]
	[InlineData("MZIK.dev")]
	[InlineData("mzik.dev:443")]
	public async Task ShortDomainVariants_AreRecognized(string hostHeader)
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<FollowShortLinkCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLinkDestination("https://example.com/", false));
		using var host = await StartHostAsync();

		var response = await SendAsync(host, hostHeader, "/uno");

		Assert.Equal(HttpStatusCode.Found, response.StatusCode);
	}

	[Fact]
	public async Task ForwardedHost_IsRecognized()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<FollowShortLinkCommand>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLinkDestination("https://example.com/", false));
		using var host = await StartHostAsync();

		var response = await SendAsync(host, "app-mzikmund.azurewebsites.net", "/uno", forwardedHost: "mzik.dev");

		Assert.Equal(HttpStatusCode.Found, response.StatusCode);
	}

	[Theory]
	[InlineData("/nope", "nope")]
	[InlineData("/a/b", "a/b")]
	[InlineData("/robots.txt", "robots.txt")]
	public async Task UnknownSlug_RedirectsToTheNotFoundPage(string path, string slug)
	{
		using var host = await StartHostAsync();

		var response = await SendAsync(host, "mzik.dev", path);

		Assert.Equal(HttpStatusCode.Found, response.StatusCode);
		Assert.Equal(
			$"https://mzikmund.dev/link-not-found?slug={Uri.EscapeDataString(slug)}",
			response.Headers.Location!.OriginalString);
	}

	[Fact]
	public async Task HeadRequest_IsFollowedButNotCounted()
	{
		_mediator
			.Setup(m => m.Send(new FollowShortLinkCommand("uno", "", false), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLinkDestination("https://example.com/", false));
		using var host = await StartHostAsync();

		var response = await SendAsync(host, "mzik.dev", "/uno", method: HttpMethod.Head);

		Assert.Equal(HttpStatusCode.Found, response.StatusCode);
	}

	[Fact]
	public async Task PostRequest_IsNotAllowed()
	{
		using var host = await StartHostAsync();

		var response = await SendAsync(host, "mzik.dev", "/uno", method: HttpMethod.Post);

		Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
		_mediator.VerifyNoOtherCalls();
	}

	[Theory]
	[InlineData("mzikmund.dev")]
	[InlineData("notmzik.dev")]
	[InlineData("localhost")]
	public async Task OtherHosts_AreLeftAlone(string hostHeader)
	{
		using var host = await StartHostAsync();

		var response = await SendAsync(host, hostHeader, "/uno");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		_mediator.VerifyNoOtherCalls();
	}

	[Fact]
	public async Task NoShortHostConfigured_LeavesEverythingAlone()
	{
		using var host = await StartHostAsync(shortHost: "");

		var response = await SendAsync(host, "mzik.dev", "/uno");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
	}

	private static async Task<HttpResponseMessage> SendAsync(
		IHost host,
		string hostHeader,
		string path,
		string? forwardedHost = null,
		HttpMethod? method = null)
	{
		HttpRequestMessage request = new(method ?? HttpMethod.Get, $"https://{hostHeader}{path}");
		if (forwardedHost is not null)
		{
			request.Headers.Add("X-Forwarded-Host", forwardedHost);
		}

		return await host.GetTestServer().CreateClient().SendAsync(request);
	}

	private async Task<IHost> StartHostAsync(string shortHost = "mzik.dev")
	{
		Mock<ISiteConfiguration> site = new();
		site.SetupGet(s => s.General).Returns(new GeneralOptions { Url = new Uri("https://mzikmund.dev") });

		var host = new HostBuilder()
			.ConfigureWebHost(webHost => webHost
				.UseTestServer()
				.ConfigureServices(services =>
				{
					services.AddSingleton(_mediator.Object);
					services.AddSingleton(site.Object);
					services.Configure<ShortLinksOptions>(options => options.Host = shortHost);
				})
				.Configure(app =>
				{
					app.UseMiddleware<ShortLinkRedirectMiddleware>();
					app.Run(context => context.Response.WriteAsync("site"));
				}))
			.Build();
		await host.StartAsync();
		return host;
	}
}
