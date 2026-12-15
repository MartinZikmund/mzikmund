using MediatR;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class CreateShortLinkHandler : IRequestHandler<CreateShortLinkCommand, ShortLink>
{
	private readonly DatabaseContext _dbContext;
	private readonly IDateProvider _dateProvider;
	private readonly ShortLinksOptions _options;

	public CreateShortLinkHandler(DatabaseContext dbContext, IDateProvider dateProvider, IOptions<ShortLinksOptions> options)
	{
		_dbContext = dbContext;
		_dateProvider = dateProvider;
		_options = options.Value;
	}

	public async Task<ShortLink> Handle(CreateShortLinkCommand request, CancellationToken cancellationToken)
	{
		var newLink = request.NewLink;
		var targetUrl = ShortLinkStore.ValidateTargetUrl(newLink.TargetUrl, _options);

		string slug;
		if (string.IsNullOrWhiteSpace(newLink.Slug))
		{
			slug = await ShortLinkStore.GenerateFreeSlugAsync(_dbContext, cancellationToken);
		}
		else
		{
			slug = ShortLinkStore.ValidateSlug(newLink.Slug);
			if (await ShortLinkStore.SlugExistsAsync(_dbContext, slug, null, cancellationToken))
			{
				throw new ShortLinkConflictException(slug);
			}
		}

		ShortLinkEntity link = new()
		{
			Id = Guid.NewGuid(),
			Slug = slug,
			TargetUrl = targetUrl,
			IsPermanent = newLink.IsPermanent,
			CreatedOn = _dateProvider.UtcNow.UtcDateTime,
		};
		_dbContext.ShortLink.Add(link);
		await ShortLinkStore.SaveAsync(_dbContext, link, cancellationToken);

		return ShortLinkStore.ToDto(link, null, _options);
	}
}
