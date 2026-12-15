using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Core.Features.Sitemap;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Filters;

namespace MZikmund.Web.Controllers.Admin;

/// <summary>
/// Represents admin operations for blog posts.
/// </summary>
[ApiController]
[Authorize(Policy = "AdminPolicy")]
[ShortLinksExceptionFilter]
[Route("api/v1/admin/posts")]
public class PostsAdminController : Controller
{
	private const int PageSize = 12; // TODO: Make page size configurable.
	private readonly IMediator _mediator;
	private readonly ICache _cache;

	/// <summary>
	/// Initializes a new instance of the <see cref="PostsAdminController"/> class.
	/// </summary>
	/// <param name="mediator">Mediator.</param>
	/// <param name="cache">Cache.</param>
	public PostsAdminController(IMediator mediator, ICache cache)
	{
		_mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
		_cache = cache;
	}

	/// <summary>
	/// Gets all posts (including unpublished and future-dated posts).
	/// </summary>
	/// <param name="pageNumber">Page number.</param>
	/// <returns>All blog posts.</returns>
	[HttpGet]
	[Route("")]
	public async Task<IActionResult> GetAll(int pageNumber = 1) =>
		Ok(await _mediator.Send(new GetAllPostsQuery(pageNumber, PageSize)));

	/// <summary>
	/// Gets a post by ID (including unpublished and future-dated posts).
	/// </summary>
	/// <param name="id">Post ID.</param>
	/// <returns>The requested blog post.</returns>
	[HttpGet]
	[Route("{id}")]
	public async Task<IActionResult> GetById(Guid id)
	{
		var post = await _mediator.Send(new GetPostByIdForAdminQuery(id));
		if (post is not null && await _mediator.Send(new GetPostShortLinkQuery(id)) is { } link)
		{
			post.ShortLinkSlug = link.Slug;
			post.ShortLinkUrl = link.ShortUrl;
		}

		return Ok(post);
	}

	/// <summary>
	/// Creates a blog post.
	/// </summary>
	/// <param name="newPost">Blog post to create.</param>
	/// <returns>Created blog post.</returns>
	[HttpPost]
	[Route("")]
	public async Task<Post> Add([FromBody] Post newPost) =>
		await AfterAsync(await _mediator.Send(new CreatePostCommand(newPost)));

	/// <summary>
	/// Updates a given blog post.
	/// </summary>
	/// <param name="postId">Post ID.</param>
	/// <param name="blogPost">Blog post.</param>
	/// <returns>Updated post.</returns>
	[HttpPut]
	[Route("{postId}")]
	public async Task<IActionResult> Update(Guid postId, [FromBody] Post updatedPost)
	{
		var updated = await _mediator.Send(new UpdatePostCommand(postId, updatedPost));
		await InvalidatePostCachesAsync();
		return Ok(updated);
	}

	/// <summary>
	/// Deletes a given blog post.
	/// </summary>
	/// <param name="postId">Post ID.</param>
	/// <returns>No content, when successful.</returns>
	[HttpDelete]
	[Route("{postId}")]
	public async Task<IActionResult> Delete(Guid postId)
	{
		await _mediator.Send(new DeletePostCommand(postId, true));
		await InvalidatePostCachesAsync();
		return NoContent();
	}

	private async Task<Post> AfterAsync(Post created)
	{
		await InvalidatePostCachesAsync();
		return created;
	}

	private async Task InvalidatePostCachesAsync()
	{
		await _cache.RemoveAsync(GetSitemapHandler.CacheKey);
		await _cache.RemoveAsync(GetRelatedPostsHandler.CacheKey);
	}
}
