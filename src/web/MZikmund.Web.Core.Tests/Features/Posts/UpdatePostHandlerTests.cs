using AutoMapper;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Core.Tests.Features.Posts;

public class UpdatePostHandlerTests
{
	[Theory]
	[InlineData("A cat on a keyboard", "A cat on a keyboard")]
	[InlineData("   ", null)]
	[InlineData(null, null)]
	public async Task Handle_PersistsHeroImageAlt(string? alt, string? expected)
	{
		Guid id = Guid.NewGuid();
		PostEntity entity = new() { Id = id, HeroImageAlt = "Previous alt", Status = PostStatus.Draft };

		Mock<IRepository<PostEntity>> posts = new();
		posts.Setup(r => r.GetAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

		UpdatePostCommandHandler handler = new(
			Mock.Of<IRepository<PostCategoryEntity>>(),
			Mock.Of<IRepository<PostTagEntity>>(),
			Mock.Of<IRepository<TagEntity>>(),
			Mock.Of<IRepository<CategoryEntity>>(),
			posts.Object,
			Mock.Of<IMapper>(),
			Mock.Of<IDateProvider>(),
			Mock.Of<ISiteConfiguration>());

		await handler.Handle(new UpdatePostCommand(id, new Post { Id = id, Title = "Title", RouteName = "title", HeroImageAlt = alt }), CancellationToken.None);

		Assert.Equal(expected, entity.HeroImageAlt);
	}

	private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
	private static readonly DateTimeOffset OriginalDate = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

	private static async Task<PostEntity> UpdateAsync(PostEntity entity, Post update)
	{
		Mock<IRepository<PostEntity>> posts = new();
		posts.Setup(r => r.GetAsync(entity.Id, It.IsAny<CancellationToken>())).ReturnsAsync(entity);

		Mock<IDateProvider> dates = new();
		dates.Setup(d => d.UtcNow).Returns(Now);

		UpdatePostCommandHandler handler = new(
			Mock.Of<IRepository<PostCategoryEntity>>(),
			Mock.Of<IRepository<PostTagEntity>>(),
			Mock.Of<IRepository<TagEntity>>(),
			Mock.Of<IRepository<CategoryEntity>>(),
			posts.Object,
			Mock.Of<IMapper>(),
			dates.Object,
			Mock.Of<ISiteConfiguration>());

		await handler.Handle(new UpdatePostCommand(entity.Id, update), CancellationToken.None);
		return entity;
	}

	private static Post Update(Guid id, bool isPublished, DateTimeOffset? publishedDate = null) =>
		new() { Id = id, Title = "Title", RouteName = "title", IsPublished = isPublished, PublishedDate = publishedDate };

	[Fact]
	public async Task Handle_UnpublishingPublishedPost_MovesItToDraftAndKeepsPublishedDate()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Published, PublishedDate = OriginalDate };

		await UpdateAsync(entity, Update(entity.Id, false, OriginalDate));

		Assert.Equal(PostStatus.Draft, entity.Status);
		Assert.Equal(OriginalDate, entity.PublishedDate);
	}

	[Fact]
	public async Task Handle_UnpublishingWithoutDate_KeepsStoredPublishedDate()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Published, PublishedDate = OriginalDate };

		await UpdateAsync(entity, Update(entity.Id, false));

		Assert.Equal(PostStatus.Draft, entity.Status);
		Assert.Equal(OriginalDate, entity.PublishedDate);
	}

	[Fact]
	public async Task Handle_UnpublishedPost_CanBeRepublishedWithItsOriginalDate()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Published, PublishedDate = OriginalDate };
		await UpdateAsync(entity, Update(entity.Id, false));

		await UpdateAsync(entity, Update(entity.Id, true));

		Assert.Equal(PostStatus.Published, entity.Status);
		Assert.Equal(OriginalDate, entity.PublishedDate);
	}

	[Fact]
	public async Task Handle_RepublishingWithNewDate_UsesThatDate()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Draft, PublishedDate = OriginalDate };

		await UpdateAsync(entity, Update(entity.Id, true, Now));

		Assert.Equal(Now, entity.PublishedDate);
	}

	[Fact]
	public async Task Handle_PublishingDraftThatNeverHadDate_UsesNow()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Draft };

		await UpdateAsync(entity, Update(entity.Id, true));

		Assert.Equal(PostStatus.Published, entity.Status);
		Assert.Equal(Now, entity.PublishedDate);
	}

	[Fact]
	public async Task Handle_SavingDraftAsDraft_StaysDraft()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Draft };

		await UpdateAsync(entity, Update(entity.Id, false));

		Assert.Equal(PostStatus.Draft, entity.Status);
		Assert.Null(entity.PublishedDate);
	}

	[Fact]
	public async Task Handle_UnpublishingPost_AllowsRouteNameChange()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Published, RouteName = "old" };

		await UpdateAsync(entity, Update(entity.Id, false));

		Assert.Equal("title", entity.RouteName);
	}

	[Fact]
	public async Task Handle_DeletedPost_StaysDeletedWhenNotPublished()
	{
		PostEntity entity = new() { Id = Guid.NewGuid(), Status = PostStatus.Deleted, PublishedDate = OriginalDate };

		await UpdateAsync(entity, Update(entity.Id, false));

		Assert.Equal(PostStatus.Deleted, entity.Status);
	}
}
