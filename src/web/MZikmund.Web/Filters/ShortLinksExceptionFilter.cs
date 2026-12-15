using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MZikmund.Web.Core.Features.ShortLinks;

namespace MZikmund.Web.Filters;

/// <summary>
/// Turns the expected failures of the short link handlers into ProblemDetails responses.
/// Anything else is a bug and is left alone, so it surfaces as a 500.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ShortLinksExceptionFilterAttribute : ExceptionFilterAttribute
{
	public override void OnException(ExceptionContext context)
	{
		int? status = context.Exception switch
		{
			ShortLinkNotFoundException => StatusCodes.Status404NotFound,
			ShortLinkValidationException => StatusCodes.Status400BadRequest,
			ShortLinkConflictException => StatusCodes.Status409Conflict,
			_ => null,
		};

		if (status is null)
		{
			return;
		}

		context.Result = new ObjectResult(new ProblemDetails { Status = status, Detail = context.Exception.Message })
		{
			StatusCode = status,
			ContentTypes = { "application/problem+json" },
		};
		context.ExceptionHandled = true;
	}
}
