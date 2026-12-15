using MediatR;
using Microsoft.EntityFrameworkCore;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;
using MZikmund.Web.Data.Extensions;

namespace MZikmund.Web.Core.Features.ShortLinks;

public sealed class FollowShortLinkHandler : IRequestHandler<FollowShortLinkCommand, ShortLinkDestination?>
{
	private readonly DatabaseContext _dbContext;
	private readonly IDateProvider _dateProvider;
	private readonly ISiteConfiguration _siteConfiguration;

	public FollowShortLinkHandler(DatabaseContext dbContext, IDateProvider dateProvider, ISiteConfiguration siteConfiguration)
	{
		_dbContext = dbContext;
		_dateProvider = dateProvider;
		_siteConfiguration = siteConfiguration;
	}

	public async Task<ShortLinkDestination?> Handle(FollowShortLinkCommand request, CancellationToken cancellationToken)
	{
		var link = await _dbContext.ShortLink
			.AsNoTracking()
			.Where(l => l.Slug == request.Slug)
			.Select(l => new
			{
				l.Id,
				l.TargetUrl,
				l.IsPermanent,
				Post = l.Post == null ? null : new { l.Post.RouteName, l.Post.Status, l.Post.PublishedDate },
			})
			.FirstOrDefaultAsync(cancellationToken);

		if (link is null)
		{
			return null;
		}

		var now = _dateProvider.UtcNow;
		var siteUrl = _siteConfiguration.General.Url.GetLeftPart(UriPartial.Authority);

		string target;
		if (link.Post is { } post)
		{
			// Checked in memory: not every provider translates DateTimeOffset comparisons.
			PostEntity probe = new() { Status = post.Status, PublishedDate = post.PublishedDate };
			if (!IsVisible(probe, now))
			{
				return null;
			}

			target = $"{siteUrl}/blog/{post.RouteName}";
		}
		else if (string.IsNullOrEmpty(link.TargetUrl))
		{
			return null;
		}
		else
		{
			target = link.TargetUrl.StartsWith('/') ? siteUrl + link.TargetUrl : link.TargetUrl;
		}

		if (request.CountClick)
		{
			var clickedOn = now.UtcDateTime;
			await _dbContext.ShortLink
				.Where(l => l.Id == link.Id)
				.ExecuteUpdateAsync(
					setters => setters
						.SetProperty(l => l.ClickCount, l => l.ClickCount + 1)
						.SetProperty(l => l.LastClickedOn, clickedOn),
					cancellationToken);
		}

		return new ShortLinkDestination(AppendQuery(target, request.QueryString), link.IsPermanent);
	}

	private static bool IsVisible(PostEntity post, DateTimeOffset now) =>
		PostEntityExtensions.IsPublishedAndVisible(now).Compile()(post);

	/// <summary>Adds the incoming query to the target, in front of any fragment.</summary>
	internal static string AppendQuery(string target, string? queryString)
	{
		var query = queryString?.TrimStart('?');
		if (string.IsNullOrEmpty(query))
		{
			return target;
		}

		var fragment = "";
		var fragmentIndex = target.IndexOf('#', StringComparison.Ordinal);
		if (fragmentIndex >= 0)
		{
			fragment = target[fragmentIndex..];
			target = target[..fragmentIndex];
		}

		var separator = target.Contains('?') ? '&' : '?';
		return $"{target}{separator}{query}{fragment}";
	}
}
