using MediatR;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Features.Tags;

/// <summary>
/// Represents a request to update a category.
/// </summary>
public record UpdateTagCommand(Guid TagId, Tag UpdatedTag) : IRequest<Tag>, IInvalidatesSearchIndex;
