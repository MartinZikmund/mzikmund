using MediatR;
using MZikmund.DataContracts.ShortLinks;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>Returns the post's short link, creating it on first use.</summary>
public record EnsurePostShortLinkCommand(Guid PostId) : IRequest<ShortLink>;
