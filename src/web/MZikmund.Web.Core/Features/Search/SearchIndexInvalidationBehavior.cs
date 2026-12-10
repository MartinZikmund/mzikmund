using MediatR;

namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// Marks a command that changes what search should find.
/// </summary>
public interface IInvalidatesSearchIndex;

/// <summary>
/// Requests a search index rebuild once a marked command has succeeded.
/// </summary>
/// <remarks>
/// Registered as an open behavior; the generic constraint keeps it off every unmarked request.
/// </remarks>
public sealed class SearchIndexInvalidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
	where TRequest : IInvalidatesSearchIndex
{
	private readonly ISearchIndexProvider _indexProvider;

	public SearchIndexInvalidationBehavior(ISearchIndexProvider indexProvider) => _indexProvider = indexProvider;

	public async Task<TResponse> Handle(
		TRequest request,
		RequestHandlerDelegate<TResponse> next,
		CancellationToken cancellationToken)
	{
		var response = await next(cancellationToken);
		_indexProvider.RequestRebuild();
		return response;
	}
}
