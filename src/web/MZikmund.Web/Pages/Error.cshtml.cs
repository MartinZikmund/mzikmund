using System.Diagnostics;
using MediatR;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MZikmund.DataContracts.Blog;
using MZikmund.Web.Core.Features.ErrorPages;
using MZikmund.Web.Core.Features.Posts;

namespace MZikmund.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
	private const int RecentPostCount = 3;

	private readonly IMediator _mediator;
	private readonly ILogger<ErrorModel> _logger;

	public ErrorModel(IMediator mediator, ILogger<ErrorModel> logger)
	{
		_mediator = mediator;
		_logger = logger;
	}

	public ErrorPageContent Content { get; private set; } = ErrorPageContent.For(StatusCodes.Status500InternalServerError);

	public ErrorPanelModel Panel { get; private set; } = null!;

	public async Task OnGet(int? statusCode)
	{
		var code = statusCode is >= 400 and < 600 ? statusCode.Value : StatusCodes.Status500InternalServerError;
		Content = ErrorPageContent.For(code);

		var searchQuery = string.Empty;
		IReadOnlyList<PostListItem> recentPosts = [];
		if (Content.ShowRecentPosts)
		{
			var originalPath = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath;
			searchQuery = ErrorSearchWords.FromPath(originalPath);
			recentPosts = await GetRecentPostsAsync();
		}

		Panel = new()
		{
			Content = Content,
			SearchQuery = searchQuery,
			RecentPosts = recentPosts,
			RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
		};
	}

	// A nice-to-have on a page that must always render, so any failure just means no list.
	private async Task<IReadOnlyList<PostListItem>> GetRecentPostsAsync()
	{
		try
		{
			var posts = await _mediator.Send(new GetPostsQuery(1, RecentPostCount), HttpContext.RequestAborted);
			return posts.Data.ToList();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			_logger.LogWarning(ex, "Could not load recent posts for the error page.");
			return [];
		}
	}
}
