using MZikmund.DataContracts.Search;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// One searchable page. <see cref="Abstract"/> and <see cref="Body"/> are plain text.
/// </summary>
public sealed record SearchDocument
{
	public required SearchResultKind Kind { get; init; }

	public Guid? Id { get; init; }

	public required string Title { get; init; }

	public required string Url { get; init; }

	public string Abstract { get; init; } = "";

	public string Body { get; init; } = "";

	/// <summary>
	/// Tag and category names, plus any other words the page should be found by.
	/// </summary>
	public IReadOnlyList<string> Keywords { get; init; } = [];

	/// <summary>
	/// When set, the document stays out of results until this moment - a scheduled post.
	/// </summary>
	public DateTimeOffset? PublishedDate { get; init; }

	public string? Category { get; init; }

	public string? CategoryUrl { get; init; }
}
