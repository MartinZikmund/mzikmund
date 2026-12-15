using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class EnsurePostShortLinkHandler : IRequestHandler<EnsurePostShortLinkCommand, ShortLink>
{
	private readonly DatabaseContext _dbContext;
	private readonly IDateProvider _dateProvider;
	private readonly ShortLinksOptions _options;

	public EnsurePostShortLinkHandler(DatabaseContext dbContext, IDateProvider dateProvider, IOptions<ShortLinksOptions> options)
	{
		_dbContext = dbContext;
		_dateProvider = dateProvider;
		_options = options.Value;
	}

	public async Task<ShortLink> Handle(EnsurePostShortLinkCommand request, CancellationToken cancellationToken)
	{
		var postTitle = await _dbContext.Post
			.Where(p => p.Id == request.PostId)
			.Select(p => p.Title)
			.FirstOrDefaultAsync(cancellationToken)
			?? throw new ShortLinkNotFoundException("Post not found.");

		var existing = await FindAsync(request.PostId, cancellationToken);
		if (existing is not null)
		{
			return ShortLinkStore.ToDto(existing, postTitle, _options);
		}

		ShortLinkEntity link = new()
		{
			Id = Guid.NewGuid(),
			Slug = await ShortLinkStore.GenerateFreeSlugAsync(_dbContext, cancellationToken),
			PostId = request.PostId,
			IsPermanent = true,
			CreatedOn = _dateProvider.UtcNow.UtcDateTime,
		};
		_dbContext.ShortLink.Add(link);

		try
		{
			await _dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException)
		{
			// A concurrent save of the same post won the unique PostId index; use its link.
			_dbContext.Entry(link).State = EntityState.Detached;
			var winner = await FindAsync(request.PostId, cancellationToken);
			if (winner is null)
			{
				throw;
			}

			link = winner;
		}

		return ShortLinkStore.ToDto(link, postTitle, _options);
	}

	private Task<ShortLinkEntity?> FindAsync(Guid postId, CancellationToken cancellationToken) =>
		_dbContext.ShortLink.AsNoTracking().FirstOrDefaultAsync(l => l.PostId == postId, cancellationToken);
}
