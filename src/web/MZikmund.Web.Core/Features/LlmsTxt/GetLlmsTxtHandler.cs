using MediatR;
using MZikmund.Web.Core.Features.Categories;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;
using MZikmund.Web.Data.Specifications.Posts;

namespace MZikmund.Web.Core.Features.LlmsTxt;

public class GetLlmsTxtHandler : IRequestHandler<GetLlmsTxtQuery, string>
{
	public const string CacheKey = "cache:llmstxt:data";
	public const int LatestPostCount = 20;
	public const int TopCategoryCount = 8;
	private const string UncategorizedRouteName = "uncategorized";
	private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(1);

	private readonly IRepository<PostEntity> _postRepository;
	private readonly IMediator _mediator;
	private readonly ICache _cache;
	private readonly IDateProvider _dateProvider;

	public GetLlmsTxtHandler(
		IRepository<PostEntity> postRepository,
		IMediator mediator,
		ICache cache,
		IDateProvider dateProvider)
	{
		_postRepository = postRepository;
		_mediator = mediator;
		_cache = cache;
		_dateProvider = dateProvider;
	}

	public async Task<string> Handle(GetLlmsTxtQuery request, CancellationToken cancellationToken)
	{
		// Host-independent data is cached; the base URL is applied per request.
		var data = await _cache.GetAsync<LlmsTxtData>(CacheKey, cancellationToken);
		if (data is null)
		{
			data = await LoadAsync(cancellationToken);
			await _cache.SetAsync(CacheKey, data, CacheTtl, cancellationToken);
		}

		return LlmsTxtBuilder.Build(request.BaseUrl, data);
	}

	private async Task<LlmsTxtData> LoadAsync(CancellationToken ct)
	{
		var posts = await _postRepository.SelectAsync(
			new GetLatestPostsSpecification(_dateProvider.UtcNow, LatestPostCount),
			p => new LlmsPost(p.RouteName, p.Title, p.Abstract, p.PublishedDate),
			ct);
		var categories = await _mediator.Send(new GetCategoriesWithPostCountQuery(), ct);

		return new(
			posts,
			categories
				.Where(c => c.PostCount > 0 && !string.Equals(c.RouteName, UncategorizedRouteName, StringComparison.OrdinalIgnoreCase))
				.OrderByDescending(c => c.PostCount)
				.ThenBy(c => c.DisplayName)
				.Take(TopCategoryCount)
				.Select(c => new LlmsCategory(c.RouteName, c.DisplayName, c.PostCount))
				.ToList());
	}
}
