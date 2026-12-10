using MediatR;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Features.Categories;

public record DeleteCategoryCommand(Guid CategoryId) : IRequest, IInvalidatesSearchIndex;
