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
	public async Task SetPostLink_CreatesAPermanentLinkWithTheChosenSlug()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		await db.SaveChangesAsync(None);
		SetPostShortLinkHandler handler = new(db, DateProvider(), Options());

		var link = await handler.Handle(new SetPostShortLinkCommand(post.Id, " Uno7 "), None);

		Assert.Equal("uno7", link.Slug);
		Assert.Equal("https://mzik.dev/uno7", link.ShortUrl);
		Assert.True(link.IsPermanent);
		Assert.Equal(post.Id, link.PostId);
		Assert.Equal("Hello world", link.PostTitle);
	}

	[Fact]
	public async Task SetPostLink_RenamesTheExistingLinkAndKeepsItsClicks()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		var existing = AddLink(db, "8txm", postId: post.Id);
		existing.ClickCount = 5;
		await db.SaveChangesAsync(None);
		SetPostShortLinkHandler handler = new(db, DateProvider(), Options());

		var link = await handler.Handle(new SetPostShortLinkCommand(post.Id, "uno7"), None);

		Assert.Equal(existing.Id, link.Id);
		Assert.Equal("uno7", link.Slug);
		Assert.Equal(5, link.ClickCount);
		Assert.Single(await db.ShortLink.ToListAsync(None));
	}

	[Fact]
	public async Task SetPostLink_SlugOfAnotherLink_IsAConflict()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		AddLink(db, "taken");
		await db.SaveChangesAsync(None);
		SetPostShortLinkHandler handler = new(db, DateProvider(), Options());

		await Assert.ThrowsAsync<ShortLinkConflictException>(() =>
			handler.Handle(new SetPostShortLinkCommand(post.Id, "taken"), None));
	}

	[Fact]
	public async Task SetPostLink_UnknownPost_IsNotFound()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		SetPostShortLinkHandler handler = new(db, DateProvider(), Options());

		await Assert.ThrowsAsync<ShortLinkNotFoundException>(() =>
			handler.Handle(new SetPostShortLinkCommand(Guid.NewGuid(), "uno7"), None));
	}

	[Fact]
	public async Task ValidatePostSlug_ReturnsItNormalized_AndAllowsThePostsOwnSlug()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var post = AddPost(db);
		AddLink(db, "mine", postId: post.Id);
		await db.SaveChangesAsync(None);
		ValidatePostShortLinkSlugHandler handler = new(db);

		Assert.Equal("fresh", await handler.Handle(new ValidatePostShortLinkSlugQuery(" Fresh ", null), None));
		Assert.Equal("mine", await handler.Handle(new ValidatePostShortLinkSlugQuery("mine", post.Id), None));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task ValidatePostSlug_TakenByAnotherLink_IsAConflict(bool forNewPost)
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var other = AddPost(db, "other");
		AddLink(db, "taken", postId: other.Id);
		AddLink(db, "manual");
		await db.SaveChangesAsync(None);
		ValidatePostShortLinkSlugHandler handler = new(db);
		Guid? postId = forNewPost ? null : Guid.NewGuid();

		await Assert.ThrowsAsync<ShortLinkConflictException>(() => handler.Handle(new ValidatePostShortLinkSlugQuery("taken", postId), None));
		await Assert.ThrowsAsync<ShortLinkConflictException>(() => handler.Handle(new ValidatePostShortLinkSlugQuery("manual", postId), None));
	}

	[Fact]
	public async Task ValidatePostSlug_InvalidSlug_IsRejected()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		ValidatePostShortLinkSlugHandler handler = new(db);

		await Assert.ThrowsAsync<ShortLinkValidationException>(() => handler.Handle(new ValidatePostShortLinkSlugQuery("bad slug", null), None));
	}

	[Fact]
	public async Task GetPostLink_ReturnsTheLinkOrNull()
	{
		using CommentsDbFixture fixture = new();
		using var db = fixture.CreateContext();
		var linked = AddPost(db, "linked");
		var plain = AddPost(db, "plain");
		AddLink(db, "uno7", postId: linked.Id);
		await db.SaveChangesAsync(None);
		GetPostShortLinkHandler handler = new(db, Options());

		Assert.Equal("https://mzik.dev/uno7", (await handler.Handle(new GetPostShortLinkQuery(linked.Id), None))!.ShortUrl);
		Assert.Null(await handler.Handle(new GetPostShortLinkQuery(plain.Id), None));
		Assert.Single(await db.ShortLink.ToListAsync(None));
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
