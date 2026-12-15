using MediatR;

namespace MZikmund.Web.Core.Features.ShortLinks;

public record DeleteShortLinkCommand(Guid Id) : IRequest;
