using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MZikmund.Web.Configuration;
using MZikmund.Web.Infrastructure;

namespace MZikmund.Web.Tests.Infrastructure;

public class PostViewRateLimitingTests
{
	private const string ConnectionIp = "198.51.100.9";

	[Fact]
	public async Task PastTheLimit_Returns429()
	{
		using var host = await StartHostAsync(new() { PermitLimit = 2, WindowMinutes = 1 });
		using var client = host.GetTestClient();

		var statuses = new List<HttpStatusCode>();
		for (var i = 0; i < 3; i++)
		{
			statuses.Add((await client.PostAsync("/views", null)).StatusCode);
		}

		Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.NoContent, HttpStatusCode.TooManyRequests], statuses);
	}

	[Fact]
	public async Task EachViewer_HasTheirOwnBudget()
	{
		using var host = await StartHostAsync(new() { PermitLimit = 1, WindowMinutes = 1 });
		using var client = host.GetTestClient();

		var first = await SendAsync(client, "203.0.113.1");
		var second = await SendAsync(client, "203.0.113.2");
		var firstAgain = await SendAsync(client, "203.0.113.1");

		Assert.Equal(HttpStatusCode.NoContent, first);
		Assert.Equal(HttpStatusCode.NoContent, second);
		Assert.Equal(HttpStatusCode.TooManyRequests, firstAgain);
	}

	[Fact]
	public void Default_AllowsAReaderPlentyOfPosts()
	{
		var rule = new RateLimitOptions().PostView;

		Assert.Equal(30, rule.PermitLimit);
		Assert.Equal(TimeSpan.FromMinutes(1), rule.Window);
	}

	[Fact]
	public async Task Rejection_DoesNotLogTheViewersIp()
	{
		CapturingLoggerProvider logs = new();
		using var host = await StartHostAsync(new() { PermitLimit = 1, WindowMinutes = 1 }, logs);
		using var client = host.GetTestClient();

		await SendAsync(client, "203.0.113.1");
		var rejected = await SendAsync(client, "203.0.113.1");

		Assert.Equal(HttpStatusCode.TooManyRequests, rejected);
		Assert.NotEmpty(logs.Messages);
		Assert.DoesNotContain(logs.Messages, m => m.Contains("203.0.113.1", StringComparison.Ordinal) || m.Contains(ConnectionIp, StringComparison.Ordinal));
	}

	private static async Task<HttpStatusCode> SendAsync(HttpClient client, string viewerIp)
	{
		using HttpRequestMessage request = new(HttpMethod.Post, "/views");
		request.Headers.Add(ViewerIp.AzureClientIpHeader, viewerIp);
		return (await client.SendAsync(request)).StatusCode;
	}

	private static async Task<IHost> StartHostAsync(RateLimitRule rule, ILoggerProvider? logs = null) =>
		await new HostBuilder()
			.ConfigureWebHost(web => web
				.UseTestServer()
				.ConfigureServices(services =>
				{
					if (logs is not null)
					{
						services.AddLogging(builder => builder.AddProvider(logs));
					}

					services.AddRouting();
					services.AddCommentRateLimiting(new RateLimitOptions { PostView = rule });
				})
				.Configure(app =>
				{
					app.Use((context, next) =>
					{
						context.Connection.RemoteIpAddress = IPAddress.Parse(ConnectionIp);
						return next();
					});
					app.UseRouting();
					app.UseRateLimiter();
					app.UseEndpoints(endpoints =>
						endpoints.MapPost("/views", () => Results.NoContent()).RequireRateLimiting(RateLimitPolicies.PostView));
				}))
			.StartAsync();

	private sealed class CapturingLoggerProvider : ILoggerProvider
	{
		public List<string> Messages { get; } = new();

		public ILogger CreateLogger(string categoryName) => new CapturingLogger(Messages);

		public void Dispose()
		{
		}

		private sealed class CapturingLogger(List<string> messages) : ILogger
		{
			public IDisposable? BeginScope<TState>(TState state)
				where TState : notnull => null;

			public bool IsEnabled(LogLevel logLevel) => true;

			public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
			{
				lock (messages)
				{
					messages.Add(formatter(state, exception));
				}
			}
		}
	}
}
