using MediatR;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Features.Posts;

public record CreatePostCommand(Post NewPost) : IRequest<Post>, IInvalidatesSearchIndex;
