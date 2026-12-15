using MediatR;
using MZikmund.DataContracts.ShortLinks;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>The post's short link, or null when it has none.</summary>
public record GetPostShortLinkQuery(Guid PostId) : IRequest<ShortLink?>;
