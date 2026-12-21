using MediatR;
using Microsoft.EntityFrameworkCore;
using MZikmund.DataContracts.Stats;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.Stats;

public sealed class GetSiteStatsHandler : IRequestHandler<GetSiteStatsQuery, SiteStatsDto>
{
	public const int TopPostCount = 10;

	public const int CalendarMonths = 12;

	private readonly DatabaseContext _dbContext;
	private readonly IDateProvider _dateProvider;

	public GetSiteStatsHandler(DatabaseContext dbContext, IDateProvider dateProvider)
	{
		_dbContext = dbContext;
		_dateProvider = dateProvider;
	}

	public async Task<SiteStatsDto> Handle(GetSiteStatsQuery request, CancellationToken cancellationToken)
	{
		var (from, to) = (request.From, request.To);
		var views = _dbContext.PostViewDaily
			.AsNoTracking()
			.Where(v => v.Date >= from && v.Date <= to);

		var bySource = await views
			.GroupBy(v => v.Source)
			.Select(g => new { Source = g.Key, Views = g.Sum(v => (long)v.Views), Visitors = g.Sum(v => (long)v.Visitors) })
			.ToDictionaryAsync(s => s.Source, s => new ViewTotalsDto(s.Views, s.Visitors), cancellationToken);
		var web = bySource.GetValueOrDefault(PostViewSource.Web) ?? new(0, 0);
		var app = bySource.GetValueOrDefault(PostViewSource.App) ?? new(0, 0);

		var byDay = await views
			.GroupBy(v => v.Date)
			.Select(g => new { Date = g.Key, Views = g.Sum(v => (long)v.Views), Visitors = g.Sum(v => (long)v.Visitors) })
			.ToDictionaryAsync(d => d.Date, d => new DailyViewsDto(d.Date, d.Views, d.Visitors), cancellationToken);
		var daily = Enumerable.Range(0, Math.Max(to.DayNumber - from.DayNumber + 1, 0))
			.Select(from.AddDays)
			.Select(date => byDay.GetValueOrDefault(date) ?? new(date, 0, 0))
			.ToList();

		return new()
		{
			From = from,
			To = to,
			Total = new(web.Views + app.Views, web.Visitors + app.Visitors),
			Web = web,
			App = app,
			Daily = daily,
			TopPosts = await GetTopPostsAsync(views, cancellationToken),
			CommentCount = await CountCommentsAsync(from, to, cancellationToken),
			PublishingCalendar = await GetPublishingCalendarAsync(to, cancellationToken),
		};
	}

	private async Task<IReadOnlyList<TopPostDto>> GetTopPostsAsync(IQueryable<PostViewDailyEntity> views, CancellationToken cancellationToken)
	{
		var top = await views
			.GroupBy(v => v.PostId)
			.Select(g => new { PostId = g.Key, Views = g.Sum(v => (long)v.Views), Visitors = g.Sum(v => (long)v.Visitors) })
			.OrderByDescending(p => p.Views)
			.ThenByDescending(p => p.Visitors)
			.Take(TopPostCount)
			.ToListAsync(cancellationToken);

		var ids = top.Select(t => t.PostId).ToList();
		var posts = await _dbContext.Post
			.AsNoTracking()
			.Where(p => ids.Contains(p.Id))
			.Select(p => new { p.Id, p.Title, p.RouteName })
			.ToDictionaryAsync(p => p.Id, cancellationToken);

		return top
			.Where(t => posts.ContainsKey(t.PostId))
			.Select(t => new TopPostDto(t.PostId, posts[t.PostId].Title, posts[t.PostId].RouteName, t.Views, t.Visitors))
			.ToList();
	}

	private Task<int> CountCommentsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
	{
		var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
		var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
		return _dbContext.Comment.CountAsync(
			c => c.Status == CommentStatus.Visible && c.CreatedOn >= start && c.CreatedOn < end,
			cancellationToken);
	}

	private async Task<IReadOnlyList<PublishedMonthDto>> GetPublishingCalendarAsync(DateOnly to, CancellationToken cancellationToken)
	{
		// Grouped in memory: not every provider translates DateTimeOffset parts, and there are few posts.
		var publishedDates = await _dbContext.Post
			.AsNoTracking()
			.Where(p => p.Status == PostStatus.Published && p.PublishedDate != null)
			.Select(p => p.PublishedDate!.Value)
			.ToListAsync(cancellationToken);

		var now = _dateProvider.UtcNow;
		var perMonth = publishedDates
			.Where(date => date <= now)
			.Select(date => date.UtcDateTime)
			.CountBy(date => (date.Year, date.Month))
			.ToDictionary();

		var firstMonth = new DateOnly(to.Year, to.Month, 1).AddMonths(-(CalendarMonths - 1));
		return Enumerable.Range(0, CalendarMonths)
			.Select(firstMonth.AddMonths)
			.Select(month => new PublishedMonthDto(month.Year, month.Month, perMonth.GetValueOrDefault((month.Year, month.Month))))
			.ToList();
	}
}
