using System.Globalization;
using MZikmund.DataContracts.Search;

namespace MZikmund.ViewModels.Items;

public sealed class SearchResultItemViewModel
{
	public SearchResultItemViewModel(SearchResultItem result)
	{
		Result = result;
		Meta = string.Join(" · ", new[]
		{
			result.PublishedDate?.ToString("MMM d, yyyy", CultureInfo.InvariantCulture),
			result.Category,
		}.Where(part => !string.IsNullOrEmpty(part)));
	}

	public SearchResultItem Result { get; }

	public string Title => Result.Title;

	public IReadOnlyList<SearchTextSegment> TitleSegments => Result.TitleSegments;

	public IReadOnlyList<SearchTextSegment> Excerpt => Result.Excerpt;

	public bool HasExcerpt => Result.Excerpt.Count > 0;

	public string Meta { get; }

	public bool HasMeta => Meta.Length > 0;

	public bool IsPost => Result.Kind == SearchResultKind.Post;
}
