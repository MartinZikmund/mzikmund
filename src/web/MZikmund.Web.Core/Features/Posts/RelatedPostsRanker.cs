using MZikmund.DataContracts.Blog;

namespace MZikmund.Web.Core.Features.Posts;

/// <summary>Picks related posts by shared tags and categories, with a recency boost.</summary>
public static class RelatedPostsRanker
{
	public const double TagWeight = 3;
	public const double CategoryWeight = 1;

	// Below a single shared category, so recency only breaks ties between similar matches.
	private const double MaxRecencyBoost = 0.5;
	private const double RecencyHalfLifeDays = 180;

	public static IReadOnlyList<PostListItem> Rank(
		IReadOnlyList<PostListItem> candidates,
		Guid currentPostId,
		IReadOnlyCollection<Guid> tagIds,
		IReadOnlyCollection<Guid> categoryIds,
		DateTimeOffset now,
		int count)
	{
		var others = candidates
			.Where(p => p.Id != currentPostId && p.PublishedDate is { } published && published <= now)
			.ToList();

		var matches = others
			.Select(p => (Post: p, Overlap: Overlap(p, tagIds, categoryIds)))
			.Where(x => x.Overlap > 0)
			.OrderByDescending(x => x.Overlap + Recency(x.Post, now))
			.ThenByDescending(x => x.Post.PublishedDate)
			.Select(x => x.Post)
			.Take(count)
			.ToList();

		if (matches.Count < count)
		{
			var latest = others
				.Except(matches)
				.OrderByDescending(p => p.PublishedDate)
				.Take(count - matches.Count);
			matches.AddRange(latest);
		}

		return matches;
	}

	private static double Overlap(PostListItem post, IReadOnlyCollection<Guid> tagIds, IReadOnlyCollection<Guid> categoryIds) =>
		post.Tags.Count(t => tagIds.Contains(t.Id)) * TagWeight +
		post.Categories.Count(c => categoryIds.Contains(c.Id)) * CategoryWeight;

	private static double Recency(PostListItem post, DateTimeOffset now)
	{
		var ageDays = Math.Max(0, (now - post.PublishedDate!.Value).TotalDays);
		return MaxRecencyBoost / (1 + ageDays / RecencyHalfLifeDays);
	}
}
