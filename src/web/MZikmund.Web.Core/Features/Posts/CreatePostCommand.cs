using MediatR;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Search;
using MZikmund.Web.Core.Features.ShortLinks;

namespace MZikmund.Web.Core.Features.Posts;

public record CreatePostCommand(Post NewPost) : IRequest<Post>, IInvalidatesSearchIndex, ISavesPostShortLink
{
	string? ISavesPostShortLink.ShortLinkSlug => NewPost.ShortLinkSlug;

	Guid? ISavesPostShortLink.ExistingPostId => null;
}
