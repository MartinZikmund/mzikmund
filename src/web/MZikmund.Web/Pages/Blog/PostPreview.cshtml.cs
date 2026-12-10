using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Pages.Blog;

public class PostPreviewModel : PageModel, IPostPageModel
{
	private readonly IMediator _mediator;
	private readonly IPostContentProcessor _postContentProcessor;
	private readonly ReadingTimeProvider _readingTime;

	public PostPreviewModel(
		IMediator mediator,
		IPostContentProcessor postContentProcessor,
		ReadingTimeProvider readingTime)
	{
		_mediator = mediator;
		_postContentProcessor = postContentProcessor;
		_readingTime = readingTime;
	}

	public Post BlogPost { get; set; } = null!;

	public string HtmlContent { get; set; } = "";

	public string MetaKeywords { get; set; } = "";

	public string? SafeHeroImageUrl { get; set; }

	public int ReadingTimeMinutes { get; private set; }

	public RelatedPostsResult? RelatedPosts => null;

	public async Task<IActionResult> OnGet(Guid previewToken)
	{
		try
		{
			BlogPost = await _mediator.Send(new GetPostByPreviewTokenQuery(previewToken));
			HtmlContent = await _postContentProcessor.ProcessAsync(BlogPost.Content);
			MetaKeywords = string.Join(", ", BlogPost.Tags.Select(t => t.DisplayName));
			ReadingTimeMinutes = await _readingTime.GetMinutesAsync(BlogPost.Id, BlogPost.LastModifiedDate, BlogPost.Content);

			// Validate and sanitize hero image URL
			// Only allow http:// and https:// URLs for security
			if (!string.IsNullOrWhiteSpace(BlogPost.HeroImageUrl) &&
				Uri.TryCreate(BlogPost.HeroImageUrl, UriKind.Absolute, out var uri) &&
				(uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
			{
				SafeHeroImageUrl = uri.ToString();
			}

			return Page();
		}
		catch (InvalidOperationException)
		{
			// Post not found or preview not available - redirect to blog home
			return Redirect("/Blog");
		}
	}
}
