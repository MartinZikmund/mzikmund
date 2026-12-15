using MediatR;
using MZikmund.DataContracts.Blog;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>
/// Marks a command that saves a post and returns it, and may carry the slug of its short link.
/// </summary>
public interface ISavesPostShortLink
{
	/// <summary>Slug chosen for the post, or empty to leave its short link as it is.</summary>
	string? ShortLinkSlug { get; }

	/// <summary>The post being updated, or null when it is being created.</summary>
	Guid? ExistingPostId { get; }
}

/// <summary>
/// Saves the short link a post was given: the slug is checked before the post is saved, so a
/// taken or invalid slug rejects the whole save, and the link is written once the post exists.
/// </summary>
/// <remarks>
/// Registered as an open behavior; the generic constraint keeps it off every unmarked request.
/// </remarks>
public sealed class PostShortLinkBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
	where TRequest : ISavesPostShortLink
{
	private readonly ISender _sender;

	public PostShortLinkBehavior(ISender sender) => _sender = sender;

	public async Task<TResponse> Handle(
		TRequest request,
		RequestHandlerDelegate<TResponse> next,
		CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(request.ShortLinkSlug))
		{
			return await next(cancellationToken);
		}

		var slug = await _sender.Send(new ValidatePostShortLinkSlugQuery(request.ShortLinkSlug, request.ExistingPostId), cancellationToken);

		var response = await next(cancellationToken);

		if (response is Post post)
		{
			var link = await _sender.Send(new SetPostShortLinkCommand(post.Id, slug), cancellationToken);
			post.ShortLinkSlug = link.Slug;
			post.ShortLinkUrl = link.ShortUrl;
		}

		return response;
	}
}
