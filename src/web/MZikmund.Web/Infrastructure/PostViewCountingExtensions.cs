using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Infrastructure;

public static class PostViewCountingExtensions
{
	/// <summary>
	/// Registers the in-memory view buffer, the daily visitor dedupe and the service that writes the
	/// counts to the database.
	/// </summary>
	public static IServiceCollection AddPostViewCounting(this IServiceCollection services)
	{
		services.AddSingleton<UniqueVisitorTracker>();
		services.AddSingleton<PostViewBuffer>();
		services.AddSingleton<PostViewFlusher>();
		services.AddHostedService(provider => new PostViewFlushService(
			provider.GetRequiredService<PostViewFlusher>(),
			provider.GetRequiredService<UniqueVisitorTracker>(),
			provider.GetRequiredService<IDateProvider>(),
			provider.GetRequiredService<ILogger<PostViewFlushService>>()));
		return services;
	}
}
