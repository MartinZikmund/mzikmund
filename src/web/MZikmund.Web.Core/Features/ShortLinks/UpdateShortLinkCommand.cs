using MediatR;
using MZikmund.DataContracts.ShortLinks;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>Changes slug, target and permanence. A link that follows a post keeps following it.</summary>
public record UpdateShortLinkCommand(Guid Id, ShortLink UpdatedLink) : IRequest<ShortLink>;
