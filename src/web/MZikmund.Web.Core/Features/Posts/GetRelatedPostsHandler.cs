using AutoMapper;
using MediatR;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Infrastructure;
using MZikmund.Web.Data.Specifications.Posts;

namespace MZikmund.Web.Core.Features.Posts;

public class GetRelatedPostsHandler : IRequestHandler<GetRelatedPostsQuery, RelatedPostsResult>
{
	public const string CacheKey = "cache:posts:related-candidates";
	public const int RelatedCount = 3;

	// Short, so a scheduled post shows up soon after its date even without an edit.
	private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

	private readonly IRepository<PostEntity> _postsRepository;
	private readonly IMapper _mapper;
	private readonly ICache _cache;
	private readonly IDateProvider _dateProvider;
	private readonly ReadingTimeProvider _readingTime;

	public GetRelatedPostsHandler(
		IRepository<PostEntity> postsRepository,
		IMapper mapper,
		ICache cache,
		IDateProvider dateProvider,
		ReadingTimeProvider readingTime)
	{
		_postsRepository = postsRepository;
		_mapper = mapper;
		_cache = cache;
		_dateProvider = dateProvider;
		_readingTime = readingTime;
	}

	public async Task<RelatedPostsResult> Handle(GetRelatedPostsQuery request, CancellationToken cancellationToken)
	{
		var post = request.Post;
		var now = _dateProvider.UtcNow;
		var candidates = await GetCandidatesAsync(now, cancellationToken);

		var related = RelatedPostsRanker.Rank(
			candidates,
			post.Id,
			post.Tags.Select(t => t.Id).ToHashSet(),
			post.Categories.Select(c => c.Id).ToHashSet(),
			now,
			RelatedCount);

		var (older, newer) = FindNeighbours(candidates, post, now);
		return new(related, older, newer);
	}

	private static (PostLink? Older, PostLink? Newer) FindNeighbours(IReadOnlyList<PostListItem> candidates, Post post, DateTimeOffset now)
	{
		if (post.PublishedDate is not { } published)
		{
			return (null, null);
		}

		var visible = candidates.Where(p => p.Id != post.Id && p.PublishedDate is { } d && d <= now).ToList();
		var older = visible
			.Where(p => p.PublishedDate < published)
			.OrderByDescending(p => p.PublishedDate)
			.FirstOrDefault();
		var newer = visible
			.Where(p => p.PublishedDate > published)
			.OrderBy(p => p.PublishedDate)
			.FirstOrDefault();

		return (ToLink(older), ToLink(newer));
	}

	private static PostLink? ToLink(PostListItem? post) => post is null ? null : new(post.RouteName, post.Title);

	private async Task<IReadOnlyList<PostListItem>> GetCandidatesAsync(DateTimeOffset now, CancellationToken ct)
	{
		var cached = await _cache.GetAsync<List<PostListItem>>(CacheKey, ct);
		if (cached is not null)
		{
			return cached;
		}

		var entities = await _postsRepository.ListAsync(new GetRelatedPostCandidatesSpecification(now));
		List<PostListItem> items = new(entities.Count);
		foreach (var entity in entities)
		{
			items.Add(new()
			{
				Id = entity.Id,
				RouteName = entity.RouteName,
				Title = entity.Title,
				Abstract = entity.Abstract,
				PublishedDate = entity.PublishedDate,
				LastModifiedDate = entity.LastModifiedDate,
				HeroImageUrl = entity.HeroImageUrl,
				HeroImageAlt = entity.HeroImageAlt,
				Tags = _mapper.Map<Tag[]>(entity.Tags),
				Categories = _mapper.Map<Category[]>(entity.Categories),
				ReadingTimeMinutes = await _readingTime.GetMinutesAsync(entity.Id, entity.LastModifiedDate, entity.Content, ct),
			});
		}

		await _cache.SetAsync(CacheKey, items, CacheTtl, ct);
		return items;
	}
}
