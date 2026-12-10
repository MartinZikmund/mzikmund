namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// A searchable page that does not live in the database, such as an app showcase.
/// </summary>
public sealed record SearchStaticEntry(string Title, string Description, string Url, IReadOnlyList<string> Keywords);

public sealed record SearchStaticContent(IReadOnlyList<SearchStaticEntry> Entries)
{
	public static SearchStaticContent None { get; } = new([]);
}
