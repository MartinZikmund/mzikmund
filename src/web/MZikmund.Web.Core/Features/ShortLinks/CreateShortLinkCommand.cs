using MediatR;
using MZikmund.DataContracts.ShortLinks;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>Creates a link to a fixed URL. An empty slug gets a random one.</summary>
public record CreateShortLinkCommand(ShortLink NewLink) : IRequest<ShortLink>;
