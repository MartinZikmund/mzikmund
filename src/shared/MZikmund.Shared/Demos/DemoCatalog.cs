using System.Text.Json;
using System.Text.Json.Serialization;

namespace MZikmund.Shared.Demos;

public enum DemoKind
{
	/// <summary>
	/// A demo inside the shared host, opened with <c>?demo=&lt;name&gt;</c>.
	/// </summary>
	Host,

	/// <summary>
	/// A standalone app published under <c>standalone/&lt;name&gt;/</c>.
	/// </summary>
	App,
}

/// <summary>
/// One entry of the published <c>demos.json</c> (MartinZikmund/mzikmund-demos).
/// </summary>
public sealed record DemoInfo(string Name, string Title, string Description, int Height, string? SourceUrl = null, double? DownloadSizeMb = null, DemoKind Kind = DemoKind.Host);

/// <summary>
/// A snapshot of the host demos and standalone apps that are published. Each kind has its own names.
/// </summary>
public sealed class DemoCatalog
{
	private readonly Dictionary<string, DemoInfo> _demos = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, DemoInfo> _apps = new(StringComparer.OrdinalIgnoreCase);

	public DemoCatalog(IEnumerable<DemoInfo> demos)
	{
		foreach (var demo in demos)
		{
			(demo.Kind == DemoKind.App ? _apps : _demos).TryAdd(demo.Name, demo);
		}
	}

	public IReadOnlyCollection<DemoInfo> All => [.. _demos.Values, .. _apps.Values];

	public DemoInfo? Find(string name) => _demos.GetValueOrDefault(name);

	public DemoInfo? FindApp(string name) => _apps.GetValueOrDefault(name);

	/// <summary>
	/// Parses <c>demos.json</c>. Entries without a name or title, or of a kind this version doesn't know, are skipped,
	/// so one bad entry doesn't take the rest down.
	/// </summary>
	/// <exception cref="JsonException">The document isn't a JSON array of demos.</exception>
	public static DemoCatalog Parse(string json)
	{
		var entries = JsonSerializer.Deserialize(json, DemoManifestJsonContext.Default.ManifestEntryArray)
			?? throw new JsonException("demos.json is empty.");

		return new(entries
			.Where(entry => !string.IsNullOrWhiteSpace(entry.Name) && !string.IsNullOrWhiteSpace(entry.Title))
			.Select(entry => (Entry: entry, Kind: ParseKind(entry.Kind)))
			.Where(item => item.Kind is not null)
			.Select(item => new DemoInfo(
				item.Entry.Name!.Trim(),
				item.Entry.Title!.Trim(),
				item.Entry.Description?.Trim() ?? "",
				item.Entry.Height ?? DemoShortcode.DefaultHeight,
				item.Entry.SourceUrl,
				item.Entry.DownloadSizeMb,
				item.Kind!.Value)));
	}

	private static DemoKind? ParseKind(string? kind)
	{
		if (string.IsNullOrWhiteSpace(kind) || kind.Trim().Equals("host", StringComparison.OrdinalIgnoreCase))
		{
			return DemoKind.Host;
		}

		return kind.Trim().Equals("app", StringComparison.OrdinalIgnoreCase) ? DemoKind.App : null;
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

internal sealed record ManifestEntry(string? Name, string? Title, string? Description, int? Height, string? SourceUrl, double? DownloadSizeMb, string? Kind);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true)]
[JsonSerializable(typeof(ManifestEntry[]))]
internal sealed partial class DemoManifestJsonContext : JsonSerializerContext;
