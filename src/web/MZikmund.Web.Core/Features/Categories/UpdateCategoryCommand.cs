using MediatR;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Core.Features.Categories;

/// <summary>
/// Represents a request to update a category.
/// </summary>
public record UpdateCategoryCommand(Guid CategoryId, Category UpdatedCategory) : IRequest<Category>, IInvalidatesSearchIndex;
