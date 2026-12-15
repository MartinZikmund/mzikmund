using Microsoft.EntityFrameworkCore;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data.Entities;
using static MZikmund.Web.Core.Tests.Features.ShortLinks.ShortLinkSeed;

namespace MZikmund.Web.Core.Tests.Features.ShortLinks;

public class ShortLinkCommandHandlerTests
{
	private static readonly CancellationToken None = CancellationToken.None;

	[Fact]
	public async Task Create_StoresNormalizedSlugAndReturnsShortUrl()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		CreateShortLinkHandler handler = new(db, DateProvider(), Options());

		var created = await handler.Handle(
			new CreateShortLinkCommand(new ShortLink { Slug = " NDC ", TargetUrl = "https://ndcoslo.com", IsPermanent = true }), None);

		Assert.Equal("ndc", created.Slug);
		Assert.Equal("https://mzik.dev/ndc", created.ShortUrl);
		Assert.Equal(Now, created.CreatedDate);
		var stored = await db.ShortLink.SingleAsync(None);
		Assert.NotEqual(Guid.Empty, stored.Id);
		Assert.Equal("https://ndcoslo.com", stored.TargetUrl);
		Assert.True(stored.IsPermanent);
	}

	[Fact]
	public async Task Create_WithoutSlug_GeneratesOne()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		CreateShortLinkHandler handler = new(db, DateProvider(), Options());

		var created = await handler.Handle(new CreateShortLinkCommand(new ShortLink { TargetUrl = "/speaking" }), None);

		Assert.True(ShortLinkRules.IsValidSlug(created.Slug));
	}

	[Theory]
	[InlineData("bad slug", "https://example.com")]
	[InlineData("ok", "javascript:alert(1)")]
	[InlineData("ok", "")]
	[InlineData("ok", "https://mzik.dev/other")]
	[InlineData("ok", "https://www.mzik.dev/other")]
	public async Task Create_InvalidInput_IsRejected(string slug, string target)
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		CreateShortLinkHandler handler = new(db, DateProvider(), Options());

		await Assert.ThrowsAsync<ShortLinkValidationException>(() =>
			handler.Handle(new CreateShortLinkCommand(new ShortLink { Slug = slug, TargetUrl = target }), None));
	}

	[Fact]
	public async Task Create_DuplicateSlug_IsAConflict()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		AddLink(db, "ndc");
		await db.SaveChangesAsync(None);
		CreateShortLinkHandler handler = new(db, DateProvider(), Options());

		await Assert.ThrowsAsync<ShortLinkConflictException>(() =>
			handler.Handle(new CreateShortLinkCommand(new ShortLink { Slug = "NDC", TargetUrl = "https://example.com" }), None));
	}

	[Fact]
	public async Task Update_ChangesSlugTargetAndPermanence_KeepsClicks()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var link = AddLink(db, "ndc");
		link.ClickCount = 7;
		await db.SaveChangesAsync(None);
		UpdateShortLinkHandler handler = new(db, Options());

		var updated = await handler.Handle(
			new UpdateShortLinkCommand(link.Id, new ShortLink { Slug = "ndc-oslo", TargetUrl = "https://ndcoslo.com", IsPermanent = true, ClickCount = 0 }), None);

		Assert.Equal("ndc-oslo", updated.Slug);
		Assert.Equal("https://ndcoslo.com", updated.TargetUrl);
		Assert.True(updated.IsPermanent);
		Assert.Equal(7, updated.ClickCount);
	}

	[Fact]
	public async Task Update_PostLink_KeepsFollowingThePost()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		var link = AddLink(db, "p1", postId: post.Id);
		await db.SaveChangesAsync(None);
		UpdateShortLinkHandler handler = new(db, Options());

		var updated = await handler.Handle(
			new UpdateShortLinkCommand(link.Id, new ShortLink { Slug = "hello", TargetUrl = "https://elsewhere.example" }), None);

		Assert.Equal("hello", updated.Slug);
		Assert.Equal(post.Id, updated.PostId);
		Assert.Null(updated.TargetUrl);
		Assert.Equal("Hello world", updated.PostTitle);
	}

	[Fact]
	public async Task Update_ToSlugOfAnotherLink_IsAConflict()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		AddLink(db, "taken");
		var link = AddLink(db, "mine");
		await db.SaveChangesAsync(None);
		UpdateShortLinkHandler handler = new(db, Options());

		await Assert.ThrowsAsync<ShortLinkConflictException>(() =>
			handler.Handle(new UpdateShortLinkCommand(link.Id, new ShortLink { Slug = "taken", TargetUrl = "https://example.com" }), None));
	}

	[Fact]
	public async Task Update_KeepingItsOwnSlug_Works()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var link = AddLink(db, "mine");
		await db.SaveChangesAsync(None);
		UpdateShortLinkHandler handler = new(db, Options());

		var updated = await handler.Handle(
			new UpdateShortLinkCommand(link.Id, new ShortLink { Slug = "mine", TargetUrl = "https://changed.example" }), None);

		Assert.Equal("https://changed.example", updated.TargetUrl);
	}

	[Fact]
	public async Task Update_UnknownLink_IsNotFound()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		UpdateShortLinkHandler handler = new(db, Options());

		await Assert.ThrowsAsync<ShortLinkNotFoundException>(() =>
			handler.Handle(new UpdateShortLinkCommand(Guid.NewGuid(), new ShortLink { Slug = "x", TargetUrl = "https://example.com" }), None));
	}

	[Fact]
	public async Task Delete_RemovesTheLink()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var link = AddLink(db, "gone");
		await db.SaveChangesAsync(None);

		await new DeleteShortLinkHandler(db).Handle(new DeleteShortLinkCommand(link.Id), None);

		Assert.Empty(await db.ShortLink.ToListAsync(None));
	}

	[Fact]
	public async Task GetAll_ReturnsNewestFirstWithPostTitles()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		AddLink(db, "old").CreatedOn = Now.UtcDateTime.AddDays(-5);
		AddLink(db, "p1", postId: post.Id).CreatedOn = Now.UtcDateTime.AddDays(-1);
		await db.SaveChangesAsync(None);

		var links = await new GetShortLinksHandler(db, Options()).Handle(new GetShortLinksQuery(), None);

		Assert.Equal(["p1", "old"], links.Select(l => l.Slug));
		Assert.Equal("Hello world", links[0].PostTitle);
		Assert.Equal("https://mzik.dev/p1", links[0].ShortUrl);
		Assert.Null(links[1].PostTitle);
	}

	[Fact]
	public async Task EnsurePostLink_CreatesAPermanentLinkOnce()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		await db.SaveChangesAsync(None);
		EnsurePostShortLinkHandler handler = new(db, DateProvider(), Options());

		var first = await handler.Handle(new EnsurePostShortLinkCommand(post.Id), None);
		var second = await handler.Handle(new EnsurePostShortLinkCommand(post.Id), None);

		Assert.Equal(first.Id, second.Id);
		Assert.Equal(first.Slug, second.Slug);
		Assert.True(first.IsPermanent);
		Assert.Equal(post.Id, first.PostId);
		Assert.Equal("Hello world", first.PostTitle);
		Assert.True(ShortLinkRules.IsValidSlug(first.Slug));
		Assert.Single(await db.ShortLink.ToListAsync(None));
	}

	[Fact]
	public async Task EnsurePostLink_UnknownPost_IsNotFound()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		EnsurePostShortLinkHandler handler = new(db, DateProvider(), Options());

		await Assert.ThrowsAsync<ShortLinkNotFoundException>(() =>
			handler.Handle(new EnsurePostShortLinkCommand(Guid.NewGuid()), None));
	}

	[Fact]
	public async Task DeletingAPost_DeletesItsLink()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		AddLink(db, "p1", postId: post.Id);
		await db.SaveChangesAsync(None);

		db.Post.Remove(post);
		await db.SaveChangesAsync(None);

		Assert.Empty(await db.ShortLink.ToListAsync(None));
	}
}
