using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;
using static MZikmund.Web.Core.Tests.Features.Stats.StatsSeed;

namespace MZikmund.Web.Core.Tests.Features.Stats;

public class RecordPostViewHandlerTests
{
	private readonly UniqueVisitorTracker _visitors = new();
	private readonly PostViewBuffer _buffer = new();

	private Task<bool> RecordAsync(
		DatabaseContext db,
		Guid postId,
		PostViewSource source = PostViewSource.Web,
		string? ip = "203.0.113.7",
		string? userAgent = Browser) =>
		new RecordPostViewHandler(db, Clock(), _visitors, _buffer)
			.Handle(new RecordPostViewCommand(postId, source, ip, userAgent), CancellationToken.None);

	[Fact]
	public async Task PublishedPost_IsCountedForToday()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		await db.SaveChangesAsync();

		Assert.True(await RecordAsync(db, post.Id, PostViewSource.App));

		var drained = _buffer.Drain();
		Assert.Equal(new PostViewCounts(1, 1), drained[new(post.Id, Today, PostViewSource.App)]);
	}

	[Fact]
	public async Task RepeatView_AddsAViewButNoVisitor()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		await db.SaveChangesAsync();

		await RecordAsync(db, post.Id);
		await RecordAsync(db, post.Id);
		await RecordAsync(db, post.Id, ip: "198.51.100.1");

		Assert.Equal(new PostViewCounts(3, 2), _buffer.Drain()[new(post.Id, Today, PostViewSource.Web)]);
	}

	[Fact]
	public async Task UnknownPost_IsIgnored()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();

		Assert.False(await RecordAsync(db, Guid.NewGuid()));
		Assert.True(_buffer.IsEmpty);
	}

	[Theory]
	[InlineData(PostStatus.Draft, -1)]
	[InlineData(PostStatus.Deleted, -1)]
	[InlineData(PostStatus.Published, 1)] // scheduled
	public async Task PostThatIsNotPubliclyVisible_IsIgnored(PostStatus status, int publishedInDays)
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db, status: status, publishedDate: Now.AddDays(publishedInDays));
		await db.SaveChangesAsync();

		Assert.False(await RecordAsync(db, post.Id));
		Assert.True(_buffer.IsEmpty);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)")]
	public async Task Bot_IsIgnored(string? userAgent)
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		await db.SaveChangesAsync();

		Assert.False(await RecordAsync(db, post.Id, userAgent: userAgent));
		Assert.True(_buffer.IsEmpty);
	}
}
