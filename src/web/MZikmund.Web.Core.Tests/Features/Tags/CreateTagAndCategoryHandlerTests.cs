using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Features.Categories;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Features.Tags;
using MZikmund.Web.Core.Mappings;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Core.Tests.Features.Tags;

public class CreateTagAndCategoryHandlerTests
{
	private static IMapper CreateMapper() =>
		new MapperConfiguration(cfg =>
		{
			cfg.AddProfile<TagMap>();
			cfg.AddProfile<CatgegoryMap>();
		}, NullLoggerFactory.Instance).CreateMapper();

	private static Mock<IRepository<T>> CapturingRepository<T>(List<T> added)
		where T : class
	{
		Mock<IRepository<T>> repository = new();
		repository
			.Setup(r => r.AddAsync(It.IsAny<T>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync((T entity, CancellationToken _) =>
			{
				added.Add(entity);
				return entity;
			});
		return repository;
	}

	[Fact]
	public async Task CreateTag_WithoutId_AssignsNewId()
	{
		List<TagEntity> added = new();
		CreateTagHandler handler = new(CapturingRepository(added).Object, CreateMapper());

		var result = await handler.Handle(new CreateTagCommand(new Tag { DisplayName = "LLMs", RouteName = "llms" }), CancellationToken.None);

		Assert.NotEqual(Guid.Empty, Assert.Single(added).Id);
		Assert.Equal(added[0].Id, result.Id);
	}

	[Fact]
	public async Task CreateTag_WithId_KeepsIt()
	{
		Guid id = Guid.NewGuid();
		List<TagEntity> added = new();
		CreateTagHandler handler = new(CapturingRepository(added).Object, CreateMapper());

		await handler.Handle(new CreateTagCommand(new Tag { Id = id, DisplayName = "Uno", RouteName = "uno" }), CancellationToken.None);

		Assert.Equal(id, Assert.Single(added).Id);
	}

	[Fact]
	public async Task CreateCategory_WithoutId_AssignsNewId()
	{
		List<CategoryEntity> added = new();
		CreateCategoryHandler handler = new(CapturingRepository(added).Object, CreateMapper());

		await handler.Handle(new CreateCategoryCommand(new Category { DisplayName = "AI", RouteName = "ai" }), CancellationToken.None);

		Assert.NotEqual(Guid.Empty, Assert.Single(added).Id);
	}

	[Fact]
	public async Task UpdatePost_UnknownTagWithId_AddsTagWithNonEmptyId()
	{
		Guid postId = Guid.NewGuid();
		PostEntity post = new() { Id = postId, Status = PostStatus.Draft };
		Mock<IRepository<PostEntity>> posts = new();
		posts.Setup(r => r.GetAsync(postId, It.IsAny<CancellationToken>())).ReturnsAsync(post);

		List<TagEntity> added = new();
		var tags = CapturingRepository(added);

		UpdatePostCommandHandler handler = new(
			Mock.Of<IRepository<PostCategoryEntity>>(),
			Mock.Of<IRepository<PostTagEntity>>(),
			tags.Object,
			Mock.Of<IRepository<CategoryEntity>>(),
			posts.Object,
			Mock.Of<IMapper>(),
			Mock.Of<IDateProvider>(),
			Mock.Of<ISiteConfiguration>());

		Post update = new()
		{
			Id = postId,
			Title = "Title",
			RouteName = "title",
			Tags = [new Tag { Id = Guid.NewGuid(), DisplayName = "LLMs" }],
		};
		await handler.Handle(new UpdatePostCommand(postId, update), CancellationToken.None);

		Assert.NotEmpty(added);
		Assert.All(added, tag => Assert.NotEqual(Guid.Empty, tag.Id));
	}
}
