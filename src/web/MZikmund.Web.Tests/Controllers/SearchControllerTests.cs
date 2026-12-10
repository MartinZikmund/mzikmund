using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using MZikmund.DataContracts.Search;
using MZikmund.Web.Controllers;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Tests.Controllers;

public class SearchControllerTests
{
	[Fact]
	public async Task Search_ReturnsTheHandlersResponse()
	{
		var (controller, mediator) = Create();
		SearchResponse expected = new() { Query = "uno", TotalCount = 0, Results = [], Topics = [] };
		mediator
			.Setup(m => m.Send(new SearchQuery("uno", 0, SearchController.DefaultLimit, 6), It.IsAny<CancellationToken>()))
			.ReturnsAsync(expected);

		var result = await controller.Search("uno");

		Assert.Same(expected, Assert.IsType<OkObjectResult>(result.Result).Value);
	}

	[Theory]
	[InlineData(0, 0, 1, 0)]
	[InlineData(-5, -5, 1, 0)]
	[InlineData(6, 12, 6, 12)]
	[InlineData(1000, 3, SearchController.MaxLimit, 3)]
	public async Task Search_ClampsLimitAndOffset(int limit, int offset, int expectedTake, int expectedSkip)
	{
		var (controller, mediator) = Create();

		await controller.Search("uno", limit, offset);

		mediator.Verify(m => m.Send(new SearchQuery("uno", expectedSkip, expectedTake, 6), It.IsAny<CancellationToken>()), Times.Once);
	}

	private static (SearchController Controller, Mock<IMediator> Mediator) Create()
	{
		Mock<IMediator> mediator = new();
		SearchController controller = new(mediator.Object)
		{
			ControllerContext = new() { HttpContext = new DefaultHttpContext() },
		};
		return (controller, mediator);
	}
}
