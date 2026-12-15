using MediatR;
using MZikmund.DataContracts.ShortLinks;

namespace MZikmund.Web.Core.Features.ShortLinks;

public record GetShortLinksQuery : IRequest<IReadOnlyList<ShortLink>>;
