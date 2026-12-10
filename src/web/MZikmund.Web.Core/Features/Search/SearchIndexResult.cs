namespace MZikmund.Web.Core.Features.Search;

/// <param name="BodyOffset">Where the first match starts in the document body, or -1 when the body did not match.</param>
public readonly record struct SearchHit(SearchDocument Document, float Score, int BodyOffset);

public readonly record struct SearchTopicHit(SearchTopicEntry Topic, int PostCount);

public sealed record SearchIndexResult(
	IReadOnlyList<SearchQueryTerm> Terms,
	int TotalCount,
	IReadOnlyList<SearchHit> Hits,
	IReadOnlyList<SearchTopicHit> Topics)
{
	public static SearchIndexResult Empty { get; } = new([], 0, [], []);
}
