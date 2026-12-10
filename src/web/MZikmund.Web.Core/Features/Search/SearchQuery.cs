using MediatR;
using MZikmund.DataContracts.Search;

namespace MZikmund.Web.Core.Features.Search;

public record SearchQuery(string? Query, int Skip = 0, int Take = 10, int MaxTopics = 6) : IRequest<SearchResponse>;
