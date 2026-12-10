using MediatR;
using MZikmund.DataContracts.Search;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Core.Features.Search;

public class SearchHandler : IRequestHandler<SearchQuery, SearchResponse>
{
	private readonly ISearchIndexProvider _indexProvider;
	private readonly IDateProvider _dateProvider;

	public SearchHandler(ISearchIndexProvider indexProvider, IDateProvider dateProvider)
	{
		_indexProvider = indexProvider;
		_dateProvider = dateProvider;
	}

	public async Task<SearchResponse> Handle(SearchQuery request, CancellationToken cancellationToken)
	{
		var query = (request.Query ?? "").Trim();
		if (query.Length > SearchIndex.MaxQueryLength)
		{
			query = query[..SearchIndex.MaxQueryLength];
		}

		var index = await _indexProvider.GetAsync(cancellationToken);
		var result = index.Search(query, _dateProvider.UtcNow, request.Skip, request.Take, request.MaxTopics);

		return new()
		{
			Query = query,
			TotalCount = result.TotalCount,
			Results = result.Hits.Select(hit => ToItem(hit, result.Terms)).ToArray(),
			Topics = result.Topics.Select(ToTopic).ToArray(),
		};
	}

	private static SearchResultItem ToItem(SearchHit hit, IReadOnlyList<SearchQueryTerm> terms)
	{
		var document = hit.Document;
		return new()
		{
			Kind = document.Kind,
			Id = document.Id,
			Title = document.Title,
			TitleSegments = SearchExcerpt.Highlight(document.Title, terms),
			Url = document.Url,
			PublishedDate = document.PublishedDate,
			Category = document.Category,
			CategoryUrl = document.CategoryUrl,
			// No match in the body means the title, a tag or the abstract matched: show the abstract.
			Excerpt = hit.BodyOffset >= 0
				? SearchExcerpt.Around(document.Body, hit.BodyOffset, terms)
				: SearchExcerpt.Around(document.Abstract, 0, terms),
		};
	}

	private static SearchTopic ToTopic(SearchTopicHit hit) =>
		new()
		{
			Kind = hit.Topic.Kind,
			DisplayName = hit.Topic.DisplayName,
			RouteName = hit.Topic.RouteName,
			Url = hit.Topic.Url,
			PostCount = hit.PostCount,
		};
}
