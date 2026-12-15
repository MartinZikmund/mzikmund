using MediatR;
using Microsoft.Extensions.Logging;
using MZikmund.DataContracts.Blog;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>
/// Marks a command that returns the saved <see cref="Post"/> and may have just published it.
/// </summary>
public interface IEnsuresPostShortLink;

/// <summary>
/// Gives every published post a short link once the marked command has succeeded.
/// </summary>
/// <remarks>
/// Registered as an open behavior; the generic constraint keeps it off every unmarked request.
/// </remarks>
public sealed class PostShortLinkBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
	where TRequest : IEnsuresPostShortLink
{
	private readonly ISender _sender;
	private readonly ILogger<PostShortLinkBehavior<TRequest, TResponse>> _logger;

	public PostShortLinkBehavior(ISender sender, ILogger<PostShortLinkBehavior<TRequest, TResponse>> logger)
	{
		_sender = sender;
		_logger = logger;
	}

	public async Task<TResponse> Handle(
		TRequest request,
		RequestHandlerDelegate<TResponse> next,
		CancellationToken cancellationToken)
	{
		var response = await next(cancellationToken);

		if (response is Post { IsPublished: true } post)
		{
			try
			{
				await _sender.Send(new EnsurePostShortLinkCommand(post.Id), cancellationToken);
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				// The post is saved; the link can still be created from the editor.
				_logger.LogWarning(ex, "Creating the short link for post {PostId} failed.", post.Id);
			}
		}

		return response;
	}
}
