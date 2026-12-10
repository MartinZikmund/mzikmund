using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Extensions;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Data.Specifications.Posts;

/// <summary>All published, visible posts with their tags and categories, for related-post ranking.</summary>
public sealed class GetRelatedPostCandidatesSpecification : BaseSpecification<PostEntity>
{
	public GetRelatedPostCandidatesSpecification(DateTimeOffset now)
	{
		AddCriteria(PostEntityExtensions.IsPublishedAndVisible(now));
		AddInclude(p => p.Include(post => post.Tags));
		AddInclude(p => p.Include(post => post.Categories));
		ApplyOrderByDescending(p => p.PublishedDate);
	}
}
