using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Extensions;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Data.Specifications.Posts;

/// <summary>All published, already visible posts (no paging, no includes).</summary>
public sealed class GetSitemapPostsSpecification : BaseSpecification<PostEntity>
{
	public GetSitemapPostsSpecification(DateTimeOffset now)
	{
		AddCriteria(PostEntityExtensions.IsPublishedAndVisible(now));
		ApplyOrderByDescending(p => p.PublishedDate);
	}
}
