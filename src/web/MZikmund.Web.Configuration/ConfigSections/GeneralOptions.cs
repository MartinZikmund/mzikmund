namespace MZikmund.Web.Configuration.ConfigSections;

public class GeneralOptions
{
	public string EngineName { get; set; } = "";

	public Uri EngineRepositoryUrl { get; set; } = null!;

	public string DefaultTitle { get; set; } = "";

	public string DefaultDescription { get; set; } = "";

	public string DefaultKeywords { get; set; } = "";

	public string TitleFormatString { get; set; } = "";

	public string DefaultCulture { get; set; } = "";

	public Uri Url { get; set; } = null!;

	public Uri WasmAppUrl { get; set; } = null!;

	/// <summary>
	/// Default host of the WASM app's Azure Static Web App; its pull request previews may call the API too.
	/// </summary>
	public string? WasmAppPreviewHost { get; set; }

	public Uri CdnUrl { get; set; } = null!;
}
