namespace MZikmund.DataContracts.Stats;

/// <summary>
/// Admin dashboard numbers for an inclusive range of UTC days.
/// </summary>
public record SiteStatsDto
{
	public required DateOnly From { get; init; }

	public required DateOnly To { get; init; }

	public required ViewTotalsDto Total { get; init; }

	/// <summary>Reads on the website.</summary>
	public required ViewTotalsDto Web { get; init; }

	/// <summary>Reads in the app, which shows posts through the embed page.</summary>
	public required ViewTotalsDto App { get; init; }

	/// <summary>One entry per day of the range, oldest first, zeros included.</summary>
	public required IReadOnlyList<DailyViewsDto> Daily { get; init; }

	/// <summary>Most read posts in the range, most views first.</summary>
	public required IReadOnlyList<TopPostDto> TopPosts { get; init; }

	/// <summary>Visible comments posted in the range.</summary>
	public required int CommentCount { get; init; }

	/// <summary>Posts published per month over the twelve months ending with <see cref="To"/>, oldest first.</summary>
	public required IReadOnlyList<PublishedMonthDto> PublishingCalendar { get; init; }
}

/// <param name="Views">Counted reads.</param>
/// <param name="Visitors">Daily unique readers, summed over the days, so a reader who returns on another day counts again.</param>
public record ViewTotalsDto(long Views, long Visitors);

public record DailyViewsDto(DateOnly Date, long Views, long Visitors);

public record TopPostDto(Guid PostId, string Title, string RouteName, long Views, long Visitors);

public record PublishedMonthDto(int Year, int Month, int PostCount);
