namespace MZikmund.Web.Infrastructure;

/// <summary>
/// Origins allowed to call the API from the WASM app: the configured app URLs, plus the
/// Azure Static Web App's default host and its pull request previews, which Azure names
/// <c>{app}-{environment}.{region}.{n}.azurestaticapps.net</c> for an app at <c>{app}.{n}.azurestaticapps.net</c>.
/// </summary>
public sealed class WasmAppOrigins
{
	private readonly HashSet<string> _exactOrigins;
	private readonly string? _previewHost;
	private readonly string? _previewPrefix;
	private readonly string? _previewSuffix;

	public WasmAppOrigins(IEnumerable<string> exactOrigins, string? previewHost)
	{
		_exactOrigins = new(exactOrigins.Select(origin => origin.TrimEnd('/')), StringComparer.OrdinalIgnoreCase);

		if (!string.IsNullOrWhiteSpace(previewHost))
		{
			var firstDot = previewHost.IndexOf('.', StringComparison.Ordinal);
			if (firstDot > 0)
			{
				_previewHost = previewHost;
				_previewPrefix = previewHost[..firstDot] + "-";
				_previewSuffix = previewHost[firstDot..];
			}
		}
	}

	public bool IsAllowed(string origin)
	{
		if (_exactOrigins.Contains(origin))
		{
			return true;
		}

		if (_previewHost is null
			|| !Uri.TryCreate(origin, UriKind.Absolute, out var uri)
			|| uri.Scheme != Uri.UriSchemeHttps
			|| !uri.IsDefaultPort
			|| uri.AbsolutePath != "/")
		{
			return false;
		}

		var host = uri.Host;
		if (string.Equals(host, _previewHost, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}

		// {prefix}{environment}.{region}{suffix}: exactly two labels between the app name and the suffix.
		if (!host.StartsWith(_previewPrefix!, StringComparison.OrdinalIgnoreCase)
			|| !host.EndsWith(_previewSuffix!, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}

		var middle = host[_previewPrefix!.Length..^_previewSuffix!.Length];
		var labels = middle.Split('.');
		return labels.Length == 2 && labels.All(label => label.Length > 0 && label.All(c => char.IsAsciiLetterOrDigit(c) || c == '-'));
	}
}
