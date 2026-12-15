using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Posts;

namespace MZikmund.Web.Pages.Blog;

public interface IPostPageModel
{
	Post BlogPost { get; set; }
	string HtmlContent { get; set; }
	string MetaKeywords { get; set; }
	string? SafeHeroImageUrl { get; set; }

	int ReadingTimeMinutes { get; }

	/// <summary>Null when not shown, e.g. on the draft preview.</summary>
	RelatedPostsResult? RelatedPosts { get; }

	/// <summary>Short link to share instead of the page's own URL, when the post has one.</summary>
	string? ShareUrl => null;
}
