using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MZikmund.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
	public string? RequestId { get; set; }

	public int StatusCode { get; private set; } = StatusCodes.Status500InternalServerError;

	public bool IsNotFound => StatusCode == StatusCodes.Status404NotFound;

	public bool ShowRequestId => !IsNotFound && !string.IsNullOrEmpty(RequestId);

	private readonly ILogger<ErrorModel> _logger;

	public ErrorModel(ILogger<ErrorModel> logger)
	{
		_logger = logger;
	}

	public void OnGet(int? statusCode)
	{
		RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
		if (statusCode is >= 400 and < 600)
		{
			StatusCode = statusCode.Value;
		}
	}
}
