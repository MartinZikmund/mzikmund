using MediatR;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>
/// Checks that a post may take this slug, before the post itself is saved. Returns it normalized.
/// </summary>
/// <param name="Slug">Slug as entered.</param>
/// <param name="PostId">The post being saved, or null for one that does not exist yet.</param>
public record ValidatePostShortLinkSlugQuery(string Slug, Guid? PostId) : IRequest<string>;
