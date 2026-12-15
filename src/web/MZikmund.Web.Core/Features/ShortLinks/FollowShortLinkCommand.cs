using MediatR;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>
/// Resolves a slug to where it redirects, or null when there is nothing to show for it.
/// </summary>
/// <param name="Slug">Normalized slug.</param>
/// <param name="QueryString">Query of the incoming request, carried over to the target.</param>
/// <param name="CountClick">Whether this request counts as a click.</param>
public record FollowShortLinkCommand(string Slug, string QueryString, bool CountClick) : IRequest<ShortLinkDestination?>;

public record ShortLinkDestination(string Url, bool IsPermanent);
