using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.DataContracts;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.ErrorPages;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Pages;

namespace MZikmund.Web.Tests.Pages;

public class ErrorModelTests
{
	private readonly Mock<IMediator> _mediator = new();

	[Fact]
	public async Task OnGet_WithNotFound_ShowsNotFoundWithoutRequestId()
	{
		var model = CreateModel();

		await model.OnGet(StatusCodes.Status404NotFound);

		Assert.Equal(ErrorPageKind.NotFound, model.Content.Kind);
		Assert.False(model.Content.ShowRequestId);
	}

	[Fact]
	public async Task OnGet_WithoutStatusCode_ShowsServerErrorWithRequestId()
	{
		var model = CreateModel();

		await model.OnGet(null);

		Assert.Equal(StatusCodes.Status500InternalServerError, model.Content.StatusCode);
		Assert.Equal(ErrorPageKind.ServerError, model.Content.Kind);
		Assert.True(model.Content.ShowRequestId);
		Assert.Equal("trace-1", model.Panel.RequestId);
	}

	[Fact]
	public async Task OnGet_WithANonErrorStatusCode_FallsBackToServerError()
	{
		var model = CreateModel();

		await model.OnGet(StatusCodes.Status200OK);

		Assert.Equal(StatusCodes.Status500InternalServerError, model.Content.StatusCode);
	}

	[Fact]
	public async Task OnGet_WithNotFound_ListsRecentPosts()
	{
		PostListItem[] posts = [new() { Title = "Fresh", RouteName = "fresh" }];
		_mediator
			.Setup(m => m.Send(It.IsAny<GetPostsQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new PagedResponse<PostListItem>(posts, 1, 3, 1));
		var model = CreateModel();

		await model.OnGet(StatusCodes.Status404NotFound);

		Assert.Equal("Fresh", Assert.Single(model.Panel.RecentPosts).Title);
	}

	[Fact]
	public async Task OnGet_WhenRecentPostsFail_StillRendersNotFound()
	{
		_mediator
			.Setup(m => m.Send(It.IsAny<GetPostsQuery>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("db down"));
		var model = CreateModel();

		await model.OnGet(StatusCodes.Status404NotFound);

		Assert.Equal(ErrorPageKind.NotFound, model.Content.Kind);
		Assert.Empty(model.Panel.RecentPosts);
	}

	[Fact]
	public async Task OnGet_WithServerError_DoesNotAskForPosts()
	{
		var model = CreateModel();

		await model.OnGet(StatusCodes.Status500InternalServerError);

		_mediator.VerifyNoOtherCalls();
	}

	private ErrorModel CreateModel() =>
		new(_mediator.Object, NullLogger<ErrorModel>.Instance)
		{
			PageContext = new PageContext { HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-1" } },
		};
}
