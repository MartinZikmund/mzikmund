namespace MZikmund.Shared.Demos;

/// <summary>
/// Bound from the <c>Demos</c> configuration section.
/// </summary>
public sealed class DemoEmbedOptions
{
	/// <summary>
	/// Root of the published demos, <c>https://cdn.mzikmund.dev/demos/</c>: the shared host, <c>demos.json</c> and <c>standalone/&lt;name&gt;/</c>.
	/// </summary>
	public string? BaseUrl { get; set; }

	/// <summary>
	/// Hosts a <c>[demo src="…"]</c> shortcode may embed. The host of <see cref="BaseUrl"/> is always allowed.
	/// </summary>
	public List<string> AllowedHosts { get; set; } = new();

	/// <summary>
	/// Approximate compressed download of the demo host, shown on the placeholder. Zero hides the figure.
	/// </summary>
	public double DownloadSizeMb { get; set; }
}
