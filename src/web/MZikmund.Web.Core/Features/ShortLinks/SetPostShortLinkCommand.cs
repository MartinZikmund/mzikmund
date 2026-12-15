using MediatR;
using MZikmund.DataContracts.ShortLinks;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>Gives the post a short link with this slug, or renames the one it has.</summary>
public record SetPostShortLinkCommand(Guid PostId, string Slug) : IRequest<ShortLink>;
