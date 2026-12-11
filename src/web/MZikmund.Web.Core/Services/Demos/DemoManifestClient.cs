using MZikmund.Shared.Demos;

namespace MZikmund.Web.Core.Services.Demos;

/// <summary>
/// Downloads <c>demos.json</c> from the published demo host at <c>Demos:BaseUrl</c>.
/// </summary>
public class DemoManifestClient(HttpClient httpClient, DemoEmbedOptions options)
{
	public Uri? ManifestUri { get; } = GetManifestUri(options.BaseUrl);

	public virtual async Task<DemoCatalog> GetCatalogAsync(CancellationToken cancellationToken)
	{
		var uri = ManifestUri ?? throw new InvalidOperationException("Demos:BaseUrl is not configured.");
		var json = await httpClient.GetStringAsync(uri, cancellationToken);
		return DemoCatalog.Parse(json);
	}

	private static Uri? GetManifestUri(string? baseUrl)
	{
		if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri)
			|| (baseUri.Scheme != Uri.UriSchemeHttps && baseUri.Scheme != Uri.UriSchemeHttp))
		{
			return null;
		}

		// Without the trailing slash, "demos.json" would replace the last folder ("demos") instead of going inside it.
		return new(new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/"), "demos.json");
	}
}
