using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;
using MZikmund.Web.Pages;

namespace MZikmund.Web.Tests.Pages;

public class ErrorModelTests
{
	[Fact]
	public void OnGet_WithNotFound_ShowsNotFoundWithoutRequestId()
	{
		var model = CreateModel();

		model.OnGet(StatusCodes.Status404NotFound);

		Assert.True(model.IsNotFound);
		Assert.False(model.ShowRequestId);
	}

	[Fact]
	public void OnGet_WithoutStatusCode_ShowsServerErrorWithRequestId()
	{
		var model = CreateModel();

		model.OnGet(null);

		Assert.Equal(StatusCodes.Status500InternalServerError, model.StatusCode);
		Assert.False(model.IsNotFound);
		Assert.True(model.ShowRequestId);
	}

	[Fact]
	public void OnGet_WithANonErrorStatusCode_FallsBackToServerError()
	{
		var model = CreateModel();

		model.OnGet(StatusCodes.Status200OK);

		Assert.Equal(StatusCodes.Status500InternalServerError, model.StatusCode);
	}

	private static ErrorModel CreateModel() =>
		new(NullLogger<ErrorModel>.Instance)
		{
			PageContext = new PageContext { HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-1" } },
		};
}
