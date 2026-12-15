using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Data;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class UpdateShortLinkHandler : IRequestHandler<UpdateShortLinkCommand, ShortLink>
{
	private readonly DatabaseContext _dbContext;
	private readonly ShortLinksOptions _options;

	public UpdateShortLinkHandler(DatabaseContext dbContext, IOptions<ShortLinksOptions> options)
	{
		_dbContext = dbContext;
		_options = options.Value;
	}

	public async Task<ShortLink> Handle(UpdateShortLinkCommand request, CancellationToken cancellationToken)
	{
		var link = await _dbContext.ShortLink.FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken)
			?? throw new ShortLinkNotFoundException("Short link not found.");

		var slug = ShortLinkStore.ValidateSlug(request.UpdatedLink.Slug);
		if (await ShortLinkStore.SlugExistsAsync(_dbContext, slug, link.Id, cancellationToken))
		{
			throw new ShortLinkConflictException(slug);
		}

		link.Slug = slug;
		link.IsPermanent = request.UpdatedLink.IsPermanent;
		if (link.PostId is null)
		{
			link.TargetUrl = ShortLinkStore.ValidateTargetUrl(request.UpdatedLink.TargetUrl, _options);
		}

		await ShortLinkStore.SaveAsync(_dbContext, link, cancellationToken);

		string? postTitle = null;
		if (link.PostId is { } postId)
		{
			postTitle = await _dbContext.Post
				.Where(p => p.Id == postId)
				.Select(p => p.Title)
				.FirstOrDefaultAsync(cancellationToken);
		}

		return ShortLinkStore.ToDto(link, postTitle, _options);
	}
}
