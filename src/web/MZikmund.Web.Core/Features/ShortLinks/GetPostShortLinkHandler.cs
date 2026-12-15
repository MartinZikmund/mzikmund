using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Data;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class GetPostShortLinkHandler : IRequestHandler<GetPostShortLinkQuery, ShortLink?>
{
	private readonly DatabaseContext _dbContext;
	private readonly ShortLinksOptions _options;

	public GetPostShortLinkHandler(DatabaseContext dbContext, IOptions<ShortLinksOptions> options)
	{
		_dbContext = dbContext;
		_options = options.Value;
	}

	public async Task<ShortLink?> Handle(GetPostShortLinkQuery request, CancellationToken cancellationToken)
	{
		var link = await _dbContext.ShortLink
			.AsNoTracking()
			.FirstOrDefaultAsync(l => l.PostId == request.PostId, cancellationToken);

		return link is null ? null : ShortLinkStore.ToDto(link, null, _options);
	}
}
