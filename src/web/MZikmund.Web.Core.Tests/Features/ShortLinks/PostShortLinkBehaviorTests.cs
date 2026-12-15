using MediatR;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Features.ShortLinks;

namespace MZikmund.Web.Core.Tests.Features.ShortLinks;

public class PostShortLinkBehaviorTests
{
	private readonly Mock<ISender> _sender = new();
	private bool _postSaved;

	private Task<Post> UpdateAsync(Post post) =>
		new PostShortLinkBehavior<UpdatePostCommand, Post>(_sender.Object)
			.Handle(new UpdatePostCommand(post.Id, post), Save(post), CancellationToken.None);

	private Task<Post> CreateAsync(Post post, Guid savedId) =>
		new PostShortLinkBehavior<CreatePostCommand, Post>(_sender.Object)
			.Handle(new CreatePostCommand(post), Save(new Post { Id = savedId }), CancellationToken.None);

	private RequestHandlerDelegate<Post> Save(Post result) => _ =>
	{
		_postSaved = true;
		return Task.FromResult(result);
	};

	[Fact]
	public async Task PostWithoutSlug_IsSavedAndItsLinkLeftAlone()
	{
		await UpdateAsync(new Post { Id = Guid.NewGuid(), IsPublished = true, ShortLinkSlug = " " });

		Assert.True(_postSaved);
		_sender.VerifyNoOtherCalls();
	}

	[Fact]
	public async Task UpdatedPostWithSlug_GetsTheLinkAndReturnsIt()
	{
		Post post = new() { Id = Guid.NewGuid(), ShortLinkSlug = " Uno7 " };
		_sender
			.Setup(s => s.Send(new ValidatePostShortLinkSlugQuery(" Uno7 ", post.Id), It.IsAny<CancellationToken>()))
			.ReturnsAsync("uno7");
		_sender
			.Setup(s => s.Send(new SetPostShortLinkCommand(post.Id, "uno7"), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLink { Slug = "uno7", ShortUrl = "https://mzik.dev/uno7" });

		var saved = await UpdateAsync(post);

		Assert.Equal("uno7", saved.ShortLinkSlug);
		Assert.Equal("https://mzik.dev/uno7", saved.ShortLinkUrl);
	}

	[Fact]
	public async Task NewPostWithSlug_IsValidatedWithoutAPostIdAndLinkedToTheSavedPost()
	{
		var savedId = Guid.NewGuid();
		_sender
			.Setup(s => s.Send(new ValidatePostShortLinkSlugQuery("uno7", null), It.IsAny<CancellationToken>()))
			.ReturnsAsync("uno7");
		_sender
			.Setup(s => s.Send(new SetPostShortLinkCommand(savedId, "uno7"), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLink { Slug = "uno7", ShortUrl = "https://mzik.dev/uno7" });

		var saved = await CreateAsync(new Post { ShortLinkSlug = "uno7" }, savedId);

		Assert.Equal("uno7", saved.ShortLinkSlug);
	}

	[Fact]
	public async Task TakenSlug_RejectsTheSaveBeforeThePostIsWritten()
	{
		Post post = new() { Id = Guid.NewGuid(), ShortLinkSlug = "taken" };
		_sender
			.Setup(s => s.Send(It.IsAny<ValidatePostShortLinkSlugQuery>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new ShortLinkConflictException("taken"));

		await Assert.ThrowsAsync<ShortLinkConflictException>(() => UpdateAsync(post));

		Assert.False(_postSaved);
	}
}
