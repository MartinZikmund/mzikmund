using MediatR;
using MZikmund.DataContracts.Blog;

namespace MZikmund.Web.Core.Features.Posts;

public record GetRelatedPostsQuery(Post Post) : IRequest<RelatedPostsResult>;

public record PostLink(string RouteName, string Title);

/// <param name="Older">The post published right before this one, if any.</param>
/// <param name="Newer">The post published right after this one, if any.</param>
public record RelatedPostsResult(IReadOnlyList<PostListItem> Related, PostLink? Older, PostLink? Newer);
