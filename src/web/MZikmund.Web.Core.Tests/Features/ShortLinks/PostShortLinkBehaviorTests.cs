using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Features.ShortLinks;

namespace MZikmund.Web.Core.Tests.Features.ShortLinks;

public class PostShortLinkBehaviorTests
{
	private readonly Mock<ISender> _sender = new();

	private Task<Post> RunAsync(Post result) =>
		new PostShortLinkBehavior<UpdatePostCommand, Post>(_sender.Object, NullLogger<PostShortLinkBehavior<UpdatePostCommand, Post>>.Instance)
			.Handle(new UpdatePostCommand(result.Id, result), _ => Task.FromResult(result), CancellationToken.None);

	[Fact]
	public async Task PublishedPost_GetsAShortLink()
	{
		Post post = new() { Id = Guid.NewGuid(), IsPublished = true };

		await RunAsync(post);

		_sender.Verify(s => s.Send(new EnsurePostShortLinkCommand(post.Id), It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task Draft_GetsNone()
	{
		await RunAsync(new Post { Id = Guid.NewGuid(), IsPublished = false });

		_sender.VerifyNoOtherCalls();
	}

	[Fact]
	public async Task FailureToCreateTheLink_DoesNotFailTheSave()
	{
		Post post = new() { Id = Guid.NewGuid(), IsPublished = true };
		_sender
			.Setup(s => s.Send(It.IsAny<EnsurePostShortLinkCommand>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("db down"));

		Assert.Same(post, await RunAsync(post));
	}
}
