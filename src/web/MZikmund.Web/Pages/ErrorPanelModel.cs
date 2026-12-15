using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.ErrorPages;

namespace MZikmund.Web.Pages;

/// <summary>
/// Everything the shared error panel renders. Plain data, so nothing here can fail on the way to the page.
/// </summary>
public sealed class ErrorPanelModel
{
	public required ErrorPageContent Content { get; init; }

	public string SearchQuery { get; init; } = string.Empty;

	public IReadOnlyList<PostListItem> RecentPosts { get; init; } = [];

	public string? RequestId { get; init; }
}
