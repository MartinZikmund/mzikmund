namespace MZikmund.Web.Configuration;

public class ShortLinksOptions
{
	/// <summary>
	/// Host of the short-link domain, for example <c>mzik.dev</c>. Empty turns the redirects off.
	/// </summary>
	public string Host { get; set; } = "";

	/// <summary>Whether <paramref name="host"/> is the short domain, with or without <c>www.</c>.</summary>
	public bool IsShortHost(string? host)
	{
		if (string.IsNullOrEmpty(Host) || string.IsNullOrEmpty(host))
		{
			return false;
		}

		const string www = "www.";
		if (host.StartsWith(www, StringComparison.OrdinalIgnoreCase))
		{
			host = host[www.Length..];
		}

		return string.Equals(host, Host, StringComparison.OrdinalIgnoreCase);
	}
}
