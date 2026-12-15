using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Data;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class GetShortLinksHandler : IRequestHandler<GetShortLinksQuery, IReadOnlyList<ShortLink>>
{
	private readonly DatabaseContext _dbContext;
	private readonly ShortLinksOptions _options;

	public GetShortLinksHandler(DatabaseContext dbContext, IOptions<ShortLinksOptions> options)
	{
		_dbContext = dbContext;
		_options = options.Value;
	}

	public async Task<IReadOnlyList<ShortLink>> Handle(GetShortLinksQuery request, CancellationToken cancellationToken)
	{
		var rows = await _dbContext.ShortLink
			.AsNoTracking()
			.OrderByDescending(l => l.CreatedOn)
			.Select(l => new { Link = l, PostTitle = l.Post != null ? l.Post.Title : null })
			.ToListAsync(cancellationToken);

		return rows.Select(r => ShortLinkStore.ToDto(r.Link, r.PostTitle, _options)).ToList();
	}
}
