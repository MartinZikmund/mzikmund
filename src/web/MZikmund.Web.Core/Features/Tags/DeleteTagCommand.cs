using MediatR;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Features.Tags;

public record DeleteTagCommand(Guid TagId) : IRequest, IInvalidatesSearchIndex;
