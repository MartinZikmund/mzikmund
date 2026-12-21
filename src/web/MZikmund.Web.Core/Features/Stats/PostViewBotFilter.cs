namespace MZikmund.Web.Core.Features.Stats;

/// <summary>
/// Spots crawlers, link previewers and scripted clients by their user agent.
/// </summary>
public static class PostViewBotFilter
{
	private static readonly string[] BotMarkers =
	[
		"bot", "crawl", "spider", "slurp", "headless", "lighthouse", "pagespeed", "phantomjs",
		"externalhit", "inspectiontool", "mediapartners", "preview", "monitor", "uptime",
		"scrapy", "python-", "curl/", "wget", "httpclient", "okhttp", "go-http-client", "node-fetch", "axios",
	];

	public static bool IsBot(string? userAgent)
	{
		if (string.IsNullOrWhiteSpace(userAgent))
		{
			return true;
		}

		// Every real browser and WebView still announces itself as Mozilla.
		if (!userAgent.Contains("Mozilla/", StringComparison.Ordinal))
		{
			return true;
		}

		foreach (var marker in BotMarkers)
		{
			if (userAgent.Contains(marker, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}

		return false;
	}
}
