using MediatR;
using MZikmund.Web.Core.Features.Categories;
using MZikmund.Web.Core.Features.Tags;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;
using MZikmund.Web.Data.Specifications.Posts;

namespace MZikmund.Web.Core.Features.Sitemap;

public class GetSitemapHandler : IRequestHandler<GetSitemapQuery, string>
{
	public const string CacheKey = "cache:sitemap:entries";
	private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(1);

	private readonly IRepository<PostEntity> _postRepository;
	private readonly IMediator _mediator;
	private readonly ICache _cache;
	private readonly IDateProvider _dateProvider;

	public GetSitemapHandler(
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

	public async Task<string> Handle(GetSitemapQuery request, CancellationToken cancellationToken)
	{
		// Entries are host-independent, so one cached copy serves every host.
		var entries = await _cache.GetAsync<List<SitemapEntry>>(CacheKey, cancellationToken);
		if (entries is null)
		{
			entries = await LoadEntriesAsync(request.StaticPaths, cancellationToken);
			await _cache.SetAsync(CacheKey, entries, CacheTtl, cancellationToken);
		}

		return SitemapXml.Build(request.BaseUrl, entries);
	}

	private async Task<List<SitemapEntry>> LoadEntriesAsync(IReadOnlyList<string> staticPaths, CancellationToken ct)
	{
		var posts = await _postRepository.SelectAsync(
			new GetSitemapPostsSpecification(_dateProvider.UtcNow),
			p => new SitemapPost(p.RouteName, p.LastModifiedDate, p.PublishedDate),
			ct);
		var categories = await _mediator.Send(new GetCategoriesWithPostCountQuery(), ct);
		var tags = await _mediator.Send(new GetTagsWithPostCountQuery(), ct);

		List<SitemapEntry> entries = new() { new("/"), new("/blog") };
		entries.AddRange(posts.Select(p => new SitemapEntry($"/blog/{p.RouteName}", p.LastModifiedDate ?? p.PublishedDate)));
		entries.Add(new("/blog/categories"));
		entries.AddRange(categories.Where(c => c.PostCount > 0).Select(c => new SitemapEntry($"/blog/categories/{c.RouteName}")));
		entries.Add(new("/blog/tags"));
		entries.AddRange(tags.Where(t => t.PostCount > 0).Select(t => new SitemapEntry($"/blog/tags/{t.RouteName}")));
		entries.AddRange(staticPaths.Select(path => new SitemapEntry(path)));
		return entries;
	}
}
