using MediatR;
using Microsoft.EntityFrameworkCore;
using MZikmund.Web.Data;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class DeleteShortLinkHandler : IRequestHandler<DeleteShortLinkCommand>
{
	private readonly DatabaseContext _dbContext;

	public DeleteShortLinkHandler(DatabaseContext dbContext) => _dbContext = dbContext;

	public Task Handle(DeleteShortLinkCommand request, CancellationToken cancellationToken) =>
		_dbContext.ShortLink.Where(l => l.Id == request.Id).ExecuteDeleteAsync(cancellationToken);
}
