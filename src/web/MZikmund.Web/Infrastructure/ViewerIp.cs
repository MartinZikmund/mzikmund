using System.Net;

namespace MZikmund.Web.Infrastructure;

/// <summary>
/// The reader's IP for the view beacon: what Front Door saw, falling back to the connection.
/// </summary>
/// <remarks>
/// Front Door overwrites <c>X-Azure-ClientIP</c>, so it cannot be forged through it. A request that skips
/// Front Door could send its own, but that only shifts its own rate limit bucket and visitor hash.
/// </remarks>
public static class ViewerIp
{
	public const string AzureClientIpHeader = "X-Azure-ClientIP";

	public static string? Resolve(HttpContext httpContext)
	{
		var header = httpContext.Request.Headers[AzureClientIpHeader].ToString();
		if (IPAddress.TryParse(header, out var frontDoorIp))
		{
			return frontDoorIp.ToString();
		}

		return httpContext.Connection.RemoteIpAddress?.ToString();
	}
}
