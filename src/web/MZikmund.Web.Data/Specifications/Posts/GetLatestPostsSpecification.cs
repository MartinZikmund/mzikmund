using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Extensions;
using MZikmund.Web.Data.Infrastructure;

namespace MZikmund.Web.Data.Specifications.Posts;

/// <summary>The newest published, already visible posts (no includes).</summary>
public sealed class GetLatestPostsSpecification : BaseSpecification<PostEntity>
{
	public GetLatestPostsSpecification(DateTimeOffset now, int count)
	{
		AddCriteria(PostEntityExtensions.IsPublishedAndVisible(now));
		ApplyOrderByDescending(p => p.PublishedDate);
		ApplyPaging(0, count);
	}
}
