using MediatR;
using Microsoft.EntityFrameworkCore;
using MZikmund.Web.Data;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class ValidatePostShortLinkSlugHandler : IRequestHandler<ValidatePostShortLinkSlugQuery, string>
{
	private readonly DatabaseContext _dbContext;

	public ValidatePostShortLinkSlugHandler(DatabaseContext dbContext) => _dbContext = dbContext;

	public async Task<string> Handle(ValidatePostShortLinkSlugQuery request, CancellationToken cancellationToken)
	{
		var slug = ShortLinkStore.ValidateSlug(request.Slug);

		var takenByAnother = await _dbContext.ShortLink
			.AnyAsync(l => l.Slug == slug && (request.PostId == null || l.PostId != request.PostId), cancellationToken);
		if (takenByAnother)
		{
			throw new ShortLinkConflictException(slug);
		}

		return slug;
	}
}
