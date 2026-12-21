using System.Net;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Moq;
using MZikmund.Web.Controllers;
using MZikmund.Web.Core.Features.Stats;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Infrastructure;

namespace MZikmund.Web.Tests.Controllers;

public class ViewsControllerTests
{
	private const string Browser = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

	private static ViewsController CreateController(Mock<IMediator> mediator, string? frontDoorIp = "203.0.113.7")
	{
		DefaultHttpContext context = new();
		context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.1");
		context.Request.Headers.UserAgent = Browser;
		if (frontDoorIp is not null)
		{
			context.Request.Headers[ViewerIp.AzureClientIpHeader] = frontDoorIp;
		}

		return new(mediator.Object) { ControllerContext = new() { HttpContext = context } };
	}

	[Theory]
	[InlineData(null, PostViewSource.Web)]
	[InlineData("web", PostViewSource.Web)]
	[InlineData("app", PostViewSource.App)]
	[InlineData("APP", PostViewSource.App)]
	[InlineData("something-else", PostViewSource.Web)]
	public async Task Record_SendsTheViewWithItsSource(string? source, PostViewSource expected)
	{
		Mock<IMediator> mediator = new();
		var postId = Guid.NewGuid();

		var result = await CreateController(mediator).Record(new() { PostId = postId, Source = source });

		Assert.IsType<NoContentResult>(result);
		mediator.Verify(m => m.Send(new RecordPostViewCommand(postId, expected, "203.0.113.7", Browser), It.IsAny<CancellationToken>()), Times.Once);
	}

	[Fact]
	public async Task Record_ReturnsNoContent_EvenWhenTheViewIsIgnored()
	{
		Mock<IMediator> mediator = new();
		mediator.Setup(m => m.Send(It.IsAny<RecordPostViewCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

		var result = await CreateController(mediator).Record(new() { PostId = Guid.NewGuid() });

		Assert.IsType<NoContentResult>(result);
	}

	[Fact]
	public async Task Record_EmptyPostId_IsNotSent()
	{
		Mock<IMediator> mediator = new();

		var result = await CreateController(mediator).Record(new() { PostId = Guid.Empty });

		Assert.IsType<NoContentResult>(result);
		mediator.Verify(m => m.Send(It.IsAny<RecordPostViewCommand>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	public void Record_IsRateLimited()
	{
		var attribute = typeof(ViewsController).GetMethod(nameof(ViewsController.Record))!
			.GetCustomAttributes(typeof(EnableRateLimitingAttribute), inherit: true)
			.Cast<EnableRateLimitingAttribute>()
			.Single();

		Assert.Equal(RateLimitPolicies.PostView, attribute.PolicyName);
	}
}
