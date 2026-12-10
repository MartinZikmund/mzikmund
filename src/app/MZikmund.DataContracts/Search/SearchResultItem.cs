namespace MZikmund.DataContracts.Search;

public record SearchResultItem
{
	public required SearchResultKind Kind { get; init; }

	/// <summary>
	/// Post ID; <c>null</c> for results that are not posts.
	/// </summary>
	public Guid? Id { get; init; }

	public required string Title { get; init; }

	/// <summary>
	/// <see cref="Title"/> split into highlighted and plain runs.
	/// </summary>
	public required IReadOnlyList<SearchTextSegment> TitleSegments { get; init; }

	/// <summary>
	/// Site-relative URL, e.g. <c>/blog/my-post</c>.
	/// </summary>
	public required string Url { get; init; }

	public DateTimeOffset? PublishedDate { get; init; }

	/// <summary>
	/// Display name of the post's first category.
	/// </summary>
	public string? Category { get; init; }

	public string? CategoryUrl { get; init; }

	/// <summary>
	/// Text around the first match in the body, or the abstract when the body did not match.
	/// </summary>
	public required IReadOnlyList<SearchTextSegment> Excerpt { get; init; }
}
