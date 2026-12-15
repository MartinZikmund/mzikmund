using Microsoft.EntityFrameworkCore;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;
using static MZikmund.Web.Core.Tests.Features.ShortLinks.ShortLinkSeed;

namespace MZikmund.Web.Core.Tests.Features.ShortLinks;

public class FollowShortLinkHandlerTests
{
	private static FollowShortLinkHandler CreateHandler(DatabaseContext db) => new(db, DateProvider(), Site());

	private static Task<ShortLinkDestination?> FollowAsync(DatabaseContext db, string slug, string query = "", bool countClick = true) =>
		CreateHandler(db).Handle(new FollowShortLinkCommand(slug, query, countClick), CancellationToken.None);

	[Fact]
	public async Task UnknownSlug_ReturnsNull()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();

		Assert.Null(await FollowAsync(db, "nope"));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task ExternalLink_ReturnsTargetAndPermanence(bool isPermanent)
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		AddLink(db, "uno", "https://github.com/unoplatform/uno", isPermanent: isPermanent);
		await db.SaveChangesAsync(CancellationToken.None);

		var destination = await FollowAsync(db, "uno");

		Assert.Equal(new ShortLinkDestination("https://github.com/unoplatform/uno", isPermanent), destination);
	}

	[Fact]
	public async Task SiteRelativeTarget_IsResolvedAgainstTheSiteUrl()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		AddLink(db, "talks", "/speaking");
		await db.SaveChangesAsync(CancellationToken.None);

		var destination = await FollowAsync(db, "talks");

		Assert.Equal("https://mzikmund.dev/speaking", destination!.Url);
	}

	[Theory]
	[InlineData("https://example.com/a", "?utm=x", "https://example.com/a?utm=x")]
	[InlineData("https://example.com/a?b=1", "?utm=x", "https://example.com/a?b=1&utm=x")]
	[InlineData("https://example.com/a#top", "?utm=x", "https://example.com/a?utm=x#top")]
	[InlineData("https://example.com/a?b=1#top", "?utm=x", "https://example.com/a?b=1&utm=x#top")]
	[InlineData("https://example.com/a", "", "https://example.com/a")]
	[InlineData("https://example.com/a", "?", "https://example.com/a")]
	public async Task QueryString_IsCarriedOver(string target, string query, string expected)
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		AddLink(db, "x", target);
		await db.SaveChangesAsync(CancellationToken.None);

		var destination = await FollowAsync(db, "x", query);

		Assert.Equal(expected, destination!.Url);
	}

	[Fact]
	public async Task PostLink_ResolvesTheCurrentPostUrl()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db, "old-name");
		AddLink(db, "p1", postId: post.Id, isPermanent: true);
		await db.SaveChangesAsync(CancellationToken.None);

		post.RouteName = "new-name";
		await db.SaveChangesAsync(CancellationToken.None);

		var destination = await FollowAsync(db, "p1");

		Assert.Equal(new ShortLinkDestination("https://mzikmund.dev/blog/new-name", true), destination);
	}

	[Theory]
	[InlineData(PostStatus.Draft, -1)]
	[InlineData(PostStatus.Deleted, -1)]
	[InlineData(PostStatus.Published, 1)]
	public async Task PostLink_ToHiddenPost_ReturnsNullAndCountsNothing(PostStatus status, int publishedInDays)
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db, status: status, publishedDate: Now.AddDays(publishedInDays));
		var link = AddLink(db, "p1", postId: post.Id);
		await db.SaveChangesAsync(CancellationToken.None);

		Assert.Null(await FollowAsync(db, "p1"));

		using var verify = fixture.CreateContext();
		Assert.Equal(0, (await verify.ShortLink.SingleAsync(l => l.Id == link.Id, CancellationToken.None)).ClickCount);
	}

	[Fact]
	public async Task Follow_CountsEveryClickAndStampsTheLastOne()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var link = AddLink(db, "uno");
		await db.SaveChangesAsync(CancellationToken.None);

		await FollowAsync(db, "uno");
		await FollowAsync(db, "uno");

		using var verify = fixture.CreateContext();
		var stored = await verify.ShortLink.SingleAsync(l => l.Id == link.Id, CancellationToken.None);
		Assert.Equal(2, stored.ClickCount);
		Assert.Equal(Now.UtcDateTime, stored.LastClickedOn);
	}

	[Fact]
	public async Task Follow_WithoutCounting_LeavesTheCountAlone()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var link = AddLink(db, "uno");
		await db.SaveChangesAsync(CancellationToken.None);

		Assert.NotNull(await FollowAsync(db, "uno", countClick: false));

		using var verify = fixture.CreateContext();
		Assert.Equal(0, (await verify.ShortLink.SingleAsync(l => l.Id == link.Id, CancellationToken.None)).ClickCount);
	}
}
