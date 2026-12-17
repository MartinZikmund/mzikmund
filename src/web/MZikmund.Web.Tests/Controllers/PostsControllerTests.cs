using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Controllers;
using MZikmund.Web.Core.Features.Posts;

namespace MZikmund.Web.Tests.Controllers;

public class PostsControllerTests
{
	[Fact]
	public async Task GetByRouteName_ReturnsThePost()
	{
		Mock<IMediator> mediator = new();
		Post post = new() { Id = Guid.NewGuid() };
		mediator.Setup(m => m.Send(new GetPostByRouteNameQuery("my-post"), It.IsAny<CancellationToken>())).ReturnsAsync(post);

		var result = await new PostsController(mediator.Object).GetByRouteName("my-post");

		Assert.Same(post, Assert.IsType<OkObjectResult>(result).Value);
	}

	[Fact]
	public async Task GetByRouteName_ReturnsNotFound_WhenNoPostIsVisible()
	{
		Mock<IMediator> mediator = new();
		mediator.Setup(m => m.Send(It.IsAny<GetPostByRouteNameQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((Post?)null);

		var result = await new PostsController(mediator.Object).GetByRouteName("nope");

		Assert.IsType<NotFoundResult>(result);
	}
}
