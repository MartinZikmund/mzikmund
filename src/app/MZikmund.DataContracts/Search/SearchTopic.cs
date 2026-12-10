namespace MZikmund.DataContracts.Search;

/// <summary>
/// A tag or category whose name matched the query; links to its post list.
/// </summary>
public record SearchTopic
{
	public required SearchTopicKind Kind { get; init; }

	public required string DisplayName { get; init; }

	public required string RouteName { get; init; }

	/// <summary>
	/// Site-relative URL of the post list.
	/// </summary>
	public required string Url { get; init; }

	public required int PostCount { get; init; }
}
