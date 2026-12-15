using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.Blog.Comments;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Features.Comments;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Services;

namespace MZikmund.Web.Pages.Blog;

public class PostModel : PageModel, IPostPageModel
{
	private readonly IHostEnvironment _host;
	private readonly IMediator _mediator;
	private readonly IPostContentProcessor _postContentProcessor;
	private readonly IInArticleAdInjector _inArticleAds;
	private readonly ReadingTimeProvider _readingTime;
	private readonly CommentsOptions _commentsOptions;
	private readonly SupabaseOptions _supabaseOptions;
	private readonly TurnstileOptions _turnstileOptions;
	private readonly ILogger<PostModel> _logger;

	public PostModel(
		IHostEnvironment host,
		IMediator mediator,
		IPostContentProcessor postContentProcessor,
		IInArticleAdInjector inArticleAds,
		ReadingTimeProvider readingTime,
		IOptions<CommentsOptions> commentsOptions,
		IOptions<SupabaseOptions> supabaseOptions,
		IOptions<TurnstileOptions> turnstileOptions,
		ILogger<PostModel> logger)
	{
		_host = host;
		_mediator = mediator;
		_postContentProcessor = postContentProcessor;
		_inArticleAds = inArticleAds;
		_readingTime = readingTime;
		_commentsOptions = commentsOptions.Value;
		_supabaseOptions = supabaseOptions.Value;
		_turnstileOptions = turnstileOptions.Value;
		_logger = logger;
	}

	public Post BlogPost { get; set; } = null!;

	public string HtmlContent { get; set; } = "";

	public string MetaKeywords { get; set; } = "";

	public string? SafeHeroImageUrl { get; set; }

	public int ReadingTimeMinutes { get; private set; }

	public RelatedPostsResult? RelatedPosts { get; private set; }

	public string? ShareUrl { get; private set; }

	/// <summary>
	/// Null when Comments:Enabled is false, in which case the section is not rendered at all.
	/// </summary>
	public CommentsSectionModel? CommentsSection { get; set; }

	public async Task<IActionResult> OnGet(string routeName, Guid? comment, string? sort)
	{
		if (await _mediator.Send(new GetPostByRouteNameQuery(routeName)) is not { } post)
		{
			return NotFound();
		}

		BlogPost = post;
		// Only here: the draft preview, embeds and feeds render the same content without in-article ads.
		HtmlContent = _inArticleAds.Inject(await _postContentProcessor.ProcessAsync(BlogPost.Content));
		MetaKeywords = string.Join(", ", BlogPost.Tags.Select(t => t.DisplayName));
		ReadingTimeMinutes = await _readingTime.GetMinutesAsync(BlogPost.Id, BlogPost.LastModifiedDate, BlogPost.Content);

		RelatedPosts = await _mediator.Send(new GetRelatedPostsQuery(BlogPost));
		ShareUrl = await GetShareUrlAsync();

		// Validate and sanitize hero image URL
		// Only allow http:// and https:// URLs for security
		if (!string.IsNullOrWhiteSpace(BlogPost.HeroImageUrl) &&
			Uri.TryCreate(BlogPost.HeroImageUrl, UriKind.Absolute, out var uri) &&
			(uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
		{
			SafeHeroImageUrl = uri.ToString();
		}

		if (_commentsOptions.Enabled)
		{
			try
			{
				CommentsSection = await LoadCommentsAsync(comment, sort);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				// The post must render even when comments are broken.
				_logger.LogError(ex, "Failed to load comments for post {PostId}.", BlogPost.Id);
			}
		}

		return Page();
	}

	// Posts from before short links existed get theirs on the first visit.
	private async Task<string?> GetShareUrlAsync()
	{
		try
		{
			var link = await _mediator.Send(new EnsurePostShortLinkCommand(BlogPost.Id), HttpContext?.RequestAborted ?? default);
			return string.IsNullOrEmpty(link?.ShortUrl) ? null : link.ShortUrl;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// The post must render even when its short link cannot be read or created.
			_logger.LogWarning(ex, "Failed to get the short link for post {PostId}.", BlogPost.Id);
			return null;
		}
	}

	private async Task<CommentsSectionModel> LoadCommentsAsync(Guid? highlightCommentId, string? sort)
	{
		var sortOrder = string.Equals(sort, "new", StringComparison.OrdinalIgnoreCase)
			? CommentSortOrder.New
			: CommentSortOrder.Top;

		// A #fragment never reaches the server, so ?comment={id} is what puts a deep-linked
		// comment from page 3 into the first paint.
		var pageNumber = 1;
		if (highlightCommentId is { } commentId)
		{
			pageNumber = await _mediator.Send(new FindCommentPageQuery(BlogPost.Id, commentId, sortOrder, CommentLimits.PageSize)) ?? 1;
		}

		var comments = await _mediator.Send(
			new GetPostCommentsQuery(BlogPost.Id, sortOrder, pageNumber, CommentLimits.PageSize));

		return new CommentsSectionModel
		{
			PostId = BlogPost.Id,
			Comments = comments,
			Sort = sortOrder,
			HighlightCommentId = highlightCommentId,
			SupabaseUrl = _supabaseOptions.BaseUrl,
			SupabasePublishableKey = _supabaseOptions.PublishableKey,
			TurnstileSiteKey = _turnstileOptions.SiteKey,
		};
	}
}
