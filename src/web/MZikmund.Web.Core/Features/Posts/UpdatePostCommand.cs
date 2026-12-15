using MediatR;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Search;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.Posts;

public record UpdatePostCommand(Guid Id, Post UpdatedPost) : IRequest<Post>, IInvalidatesSearchIndex, ISavesPostShortLink
{
	string? ISavesPostShortLink.ShortLinkSlug => UpdatedPost.ShortLinkSlug;

	Guid? ISavesPostShortLink.ExistingPostId => Id;
}

