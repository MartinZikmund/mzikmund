using MediatR;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Features.Posts;

public record DeletePostCommand(Guid postId, bool softDelete) : IRequest, IInvalidatesSearchIndex;
