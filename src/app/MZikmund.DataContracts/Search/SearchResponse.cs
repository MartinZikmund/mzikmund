namespace MZikmund.DataContracts.Search;

public record SearchResponse
{
	public required string Query { get; init; }

	/// <summary>
	/// Number of matching results overall, not just the ones in <see cref="Results"/>.
	/// </summary>
	public required int TotalCount { get; init; }

	public required IReadOnlyList<SearchResultItem> Results { get; init; }

	public required IReadOnlyList<SearchTopic> Topics { get; init; }
}
