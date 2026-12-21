using MZikmund.DataContracts.Stats;
using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;
using static MZikmund.Web.Core.Tests.Features.Comments.CommentSeed;
using static MZikmund.Web.Core.Tests.Features.Stats.StatsSeed;
using DataCommentStatus = MZikmund.Web.Data.Entities.CommentStatus;

namespace MZikmund.Web.Core.Tests.Features.Stats;

public class GetSiteStatsHandlerTests
{
	private static readonly DateOnly From = Today.AddDays(-6);

	private static Task<SiteStatsDto> GetAsync(DatabaseContext db, DateOnly? from = null, DateOnly? to = null) =>
		new GetSiteStatsHandler(db, Clock())
			.Handle(new GetSiteStatsQuery(from ?? From, to ?? Today), CancellationToken.None);

	[Fact]
	public async Task Totals_AreSplitBySource_AndLimitedToTheRange()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = StatsSeed.AddPost(db);
		AddViews(db, post.Id, Today, 10, 5);
		AddViews(db, post.Id, Today, 3, 2, PostViewSource.App);
		AddViews(db, post.Id, From, 1, 1);
		AddViews(db, post.Id, From.AddDays(-1), 100, 100);
		AddViews(db, post.Id, Today.AddDays(1), 100, 100, PostViewSource.App);
		await db.SaveChangesAsync();

		var stats = await GetAsync(db);

		Assert.Equal((From, Today), (stats.From, stats.To));
		Assert.Equal(new ViewTotalsDto(11, 6), stats.Web);
		Assert.Equal(new ViewTotalsDto(3, 2), stats.App);
		Assert.Equal(new ViewTotalsDto(14, 8), stats.Total);
	}

	[Fact]
	public async Task Daily_CoversEveryDayOfTheRange_WithZeros()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var first = StatsSeed.AddPost(db, "first");
		var second = StatsSeed.AddPost(db, "second");
		AddViews(db, first.Id, From, 2, 1);
		AddViews(db, second.Id, From, 3, 3, PostViewSource.App);
		AddViews(db, first.Id, Today, 4, 2);
		await db.SaveChangesAsync();

		var stats = await GetAsync(db);

		Assert.Equal(Enumerable.Range(0, 7).Select(From.AddDays), stats.Daily.Select(d => d.Date));
		Assert.Equal(new DailyViewsDto(From, 5, 4), stats.Daily[0]);
		Assert.All(stats.Daily.Skip(1).Take(5), d => Assert.Equal((0L, 0L), (d.Views, d.Visitors)));
		Assert.Equal(new DailyViewsDto(Today, 4, 2), stats.Daily[6]);
	}

	[Fact]
	public async Task TopPosts_AreRankedByViewsAcrossSourcesAndDays()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var quiet = StatsSeed.AddPost(db, "quiet", "Quiet");
		var popular = StatsSeed.AddPost(db, "popular", "Popular");
		var unread = StatsSeed.AddPost(db, "unread", "Unread");
		AddViews(db, quiet.Id, Today, 3, 3);
		AddViews(db, popular.Id, Today, 4, 2);
		AddViews(db, popular.Id, Today, 2, 1, PostViewSource.App);
		AddViews(db, popular.Id, From, 1, 1);
		AddViews(db, quiet.Id, From.AddDays(-1), 50, 50);
		await db.SaveChangesAsync();

		var stats = await GetAsync(db);

		Assert.Equal(
			[
				new TopPostDto(popular.Id, "Popular", "popular", 7, 4),
				new TopPostDto(quiet.Id, "Quiet", "quiet", 3, 3),
			],
			stats.TopPosts);
		Assert.DoesNotContain(stats.TopPosts, p => p.PostId == unread.Id);
	}

	[Fact]
	public async Task TopPosts_AreCapped()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		for (var i = 1; i <= GetSiteStatsHandler.TopPostCount + 2; i++)
		{
			var post = StatsSeed.AddPost(db, $"post-{i}");
			AddViews(db, post.Id, Today, i, 1);
		}

		await db.SaveChangesAsync();

		var stats = await GetAsync(db);

		Assert.Equal(GetSiteStatsHandler.TopPostCount, stats.TopPosts.Count);
		Assert.Equal(GetSiteStatsHandler.TopPostCount + 2, stats.TopPosts[0].Views);
	}

	[Fact]
	public async Task CommentCount_CountsVisibleCommentsPostedInTheRange()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = StatsSeed.AddPost(db);
		var author = Guid.NewGuid();
		AddAuthor(db, author, "Reader");
		var start = From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
		var end = Today.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
		AddComment(db, post.Id, author, createdOn: start);
		AddComment(db, post.Id, author, createdOn: end);
		AddComment(db, post.Id, author, createdOn: start.AddSeconds(-1));
		AddComment(db, post.Id, author, createdOn: end.AddSeconds(1));
		AddComment(db, post.Id, author, createdOn: start.AddHours(1), status: DataCommentStatus.HiddenByModerator);
		AddComment(db, post.Id, author, createdOn: start.AddHours(1), status: DataCommentStatus.DeletedByAuthor);
		await db.SaveChangesAsync();

		var stats = await GetAsync(db);

		Assert.Equal(2, stats.CommentCount);
	}

	[Fact]
	public async Task PublishingCalendar_CountsPublicPostsPerMonth_ForTwelveMonths()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		DateTimeOffset Published(int year, int month, int day) => new(year, month, day, 9, 0, 0, TimeSpan.Zero);
		StatsSeed.AddPost(db, "dec-1", publishedDate: Published(2026, 12, 1));
		StatsSeed.AddPost(db, "dec-2", publishedDate: Published(2026, 12, 15));
		StatsSeed.AddPost(db, "nov", publishedDate: Published(2026, 11, 3));
		StatsSeed.AddPost(db, "jan", publishedDate: Published(2026, 1, 31));
		StatsSeed.AddPost(db, "too-old", publishedDate: Published(2025, 12, 31));
		StatsSeed.AddPost(db, "draft", status: PostStatus.Draft, publishedDate: Published(2026, 12, 2));
		StatsSeed.AddPost(db, "deleted", status: PostStatus.Deleted, publishedDate: Published(2026, 12, 2));
		StatsSeed.AddPost(db, "scheduled", publishedDate: Published(2026, 12, 25));
		await db.SaveChangesAsync();

		var stats = await GetAsync(db);

		Assert.Equal(
			Enumerable.Range(1, 12).Select(m => (2026, m)),
			stats.PublishingCalendar.Select(m => (m.Year, m.Month)));
		Assert.Equal(2, stats.PublishingCalendar[11].PostCount);
		Assert.Equal(1, stats.PublishingCalendar[10].PostCount);
		Assert.Equal(1, stats.PublishingCalendar[0].PostCount);
		Assert.Equal(4, stats.PublishingCalendar.Sum(m => m.PostCount));
	}

	[Fact]
	public async Task EmptyDatabase_ReturnsZeros()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();

		var stats = await GetAsync(db);

		Assert.Equal(new ViewTotalsDto(0, 0), stats.Total);
		Assert.Equal(7, stats.Daily.Count);
		Assert.Empty(stats.TopPosts);
		Assert.Equal(0, stats.CommentCount);
		Assert.Equal(12, stats.PublishingCalendar.Count);
	}
}
