using Moq;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Tests.Features.Stats;

internal static class StatsSeed
{
	public static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

	public static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

	public const string Browser = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

	public static IDateProvider Clock(DateTimeOffset? now = null)
	{
		Mock<IDateProvider> clock = new();
		clock.SetupGet(c => c.UtcNow).Returns(now ?? Now);
		clock.SetupGet(c => c.Now).Returns(now ?? Now);
		return clock.Object;
	}

	public static PostEntity AddPost(
		DatabaseContext db,
		string routeName = "hello-world",
		string title = "Hello world",
		PostStatus status = PostStatus.Published,
		DateTimeOffset? publishedDate = null)
	{
		PostEntity post = new()
		{
			Id = Guid.NewGuid(),
			Title = title,
			RouteName = routeName,
			LanguageCode = "en-US",
			Content = "content",
			Abstract = "abstract",
			Status = status,
			CreatedDate = Now.AddDays(-60),
			PublishedDate = publishedDate ?? Now.AddDays(-30),
		};
		db.Post.Add(post);
		return post;
	}

	public static PostViewDailyEntity AddViews(
		DatabaseContext db,
		Guid postId,
		DateOnly date,
		int views,
		int visitors,
		PostViewSource source = PostViewSource.Web)
	{
		PostViewDailyEntity row = new()
		{
			PostId = postId,
			Date = date,
			Source = source,
			Views = views,
			Visitors = visitors,
		};
		db.PostViewDaily.Add(row);
		return row;
	}
}
