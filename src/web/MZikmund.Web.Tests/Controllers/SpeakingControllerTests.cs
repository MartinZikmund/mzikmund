using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using MZikmund.DataContracts.Speaking;
using MZikmund.Web.Controllers;
using MZikmund.Web.Core.Features.Speaking;

namespace MZikmund.Web.Tests.Controllers;

public class SpeakingControllerTests
{
	[Fact]
	public async Task GetSpeaking_MapsTheUnfilteredOverview()
	{
		Mock<IMediator> mediator = new();
		SpeakingCatalog catalog = new()
		{
			Talks = [new() { Title = "Talk", Event = "Conf", Date = new(2025, 1, 1), Topics = ["C#"] }],
		};
		mediator
			.Setup(m => m.Send(new GetSpeakingOverviewQuery(null), It.IsAny<CancellationToken>()))
			.ReturnsAsync(SpeakingOverviewBuilder.Build(catalog, new(2026, 12, 10), null));
		SpeakingController controller = new(mediator.Object)
		{
			ControllerContext = new() { HttpContext = new DefaultHttpContext() },
		};

		var result = await controller.GetSpeaking();

		var dto = Assert.IsType<SpeakingDto>(Assert.IsType<OkObjectResult>(result.Result).Value);
		Assert.Equal("Talk", dto.PastByYear.Single().Talks.Single().Title);
	}

	[Fact]
	public void GetSpeaking_IsCacheable()
	{
		var attribute = typeof(SpeakingController).GetMethod(nameof(SpeakingController.GetSpeaking))!
			.GetCustomAttributes(typeof(ResponseCacheAttribute), false)
			.Cast<ResponseCacheAttribute>()
			.Single();

		Assert.True(attribute.Duration > 0);
		Assert.NotEqual(ResponseCacheLocation.None, attribute.Location);
	}
}
