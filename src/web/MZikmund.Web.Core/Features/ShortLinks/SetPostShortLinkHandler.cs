using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class SetPostShortLinkHandler : IRequestHandler<SetPostShortLinkCommand, ShortLink>
{
	private readonly DatabaseContext _dbContext;
	private readonly IDateProvider _dateProvider;
	private readonly ShortLinksOptions _options;

	public SetPostShortLinkHandler(DatabaseContext dbContext, IDateProvider dateProvider, IOptions<ShortLinksOptions> options)
	{
		_dbContext = dbContext;
		_dateProvider = dateProvider;
		_options = options.Value;
	}

	public async Task<ShortLink> Handle(SetPostShortLinkCommand request, CancellationToken cancellationToken)
	{
		var slug = ShortLinkStore.ValidateSlug(request.Slug);

		var postTitle = await _dbContext.Post
			.Where(p => p.Id == request.PostId)
			.Select(p => p.Title)
			.FirstOrDefaultAsync(cancellationToken)
			?? throw new ShortLinkNotFoundException("Post not found.");

		var link = await _dbContext.ShortLink.FirstOrDefaultAsync(l => l.PostId == request.PostId, cancellationToken);
		if (await ShortLinkStore.SlugExistsAsync(_dbContext, slug, link?.Id, cancellationToken))
		{
			throw new ShortLinkConflictException(slug);
		}

		if (link is null)
		{
			link = new ShortLinkEntity
			{
				Id = Guid.NewGuid(),
				PostId = request.PostId,
				IsPermanent = true,
				CreatedOn = _dateProvider.UtcNow.UtcDateTime,
			};
			_dbContext.ShortLink.Add(link);
		}

		link.Slug = slug;
		await ShortLinkStore.SaveAsync(_dbContext, link, cancellationToken);

		return ShortLinkStore.ToDto(link, postTitle, _options);
	}
}
