using MZikmund.DataContracts.Search;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// A tag or category, with the publish dates of its posts so the visible count can be worked out
/// at query time.
/// </summary>
public sealed record SearchTopicEntry(
	SearchTopicKind Kind,
	string DisplayName,
	string RouteName,
	IReadOnlyList<DateTimeOffset> PostDates)
{
	public string Url => Kind == SearchTopicKind.Tag ? $"/blog/tags/{RouteName}" : $"/blog/categories/{RouteName}";
}
