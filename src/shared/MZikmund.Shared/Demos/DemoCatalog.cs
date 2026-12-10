using System.Text.Json;
using System.Text.Json.Serialization;

namespace MZikmund.Shared.Demos;

/// <summary>
/// One entry of the demo host's <c>demos.json</c> (MartinZikmund/mzikmund-demos).
/// </summary>
public sealed record DemoInfo(string Name, string Title, string Description, int Height, string? SourceUrl = null, double? DownloadSizeMb = null);

/// <summary>
/// A snapshot of the demos a published demo host offers.
/// </summary>
public sealed class DemoCatalog
{
	private readonly Dictionary<string, DemoInfo> _demos;

	public DemoCatalog(IEnumerable<DemoInfo> demos)
	{
		_demos = new(StringComparer.OrdinalIgnoreCase);
		foreach (var demo in demos)
		{
			_demos.TryAdd(demo.Name, demo);
		}
	}

	public IReadOnlyCollection<DemoInfo> All => _demos.Values;

	public DemoInfo? Find(string name) => _demos.GetValueOrDefault(name);

	/// <summary>
	/// Parses <c>demos.json</c>. Entries without a name or title are skipped, so one bad entry doesn't take the rest down.
	/// </summary>
	/// <exception cref="JsonException">The document isn't a JSON array of demos.</exception>
	public static DemoCatalog Parse(string json)
	{
		var entries = JsonSerializer.Deserialize(json, DemoManifestJsonContext.Default.ManifestEntryArray)
			?? throw new JsonException("demos.json is empty.");

		return new(entries
			.Where(entry => !string.IsNullOrWhiteSpace(entry.Name) && !string.IsNullOrWhiteSpace(entry.Title))
			.Select(entry => new DemoInfo(
				entry.Name!.Trim(),
				entry.Title!.Trim(),
				entry.Description?.Trim() ?? "",
				entry.Height ?? DemoShortcode.DefaultHeight,
				entry.SourceUrl,
				entry.DownloadSizeMb)));
	}
}

/// <summary>
/// Supplies the current demo catalog to the synchronous Markdown renderer.
/// </summary>
public interface IDemoCatalogProvider
{
	/// <summary>
	/// The last catalog loaded, or <c>null</c> when none could be loaded (yet).
	/// </summary>
	DemoCatalog? Current { get; }
}

/// <summary>
/// For renderers without access to the demo host, such as the app's editor preview: named demos show a notice.
/// </summary>
public sealed class NoDemoCatalogProvider : IDemoCatalogProvider
{
	public static NoDemoCatalogProvider Instance { get; } = new();

	public DemoCatalog? Current => null;
}

internal sealed record ManifestEntry(string? Name, string? Title, string? Description, int? Height, string? SourceUrl, double? DownloadSizeMb);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true)]
[JsonSerializable(typeof(ManifestEntry[]))]
internal sealed partial class DemoManifestJsonContext : JsonSerializerContext;
