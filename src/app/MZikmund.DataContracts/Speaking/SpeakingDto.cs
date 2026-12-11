namespace MZikmund.DataContracts.Speaking;

/// <summary>
/// Every talk from the website's Speaking page, split around today.
/// </summary>
public record SpeakingDto
{
	/// <summary>
	/// Talks from today on, soonest first.
	/// </summary>
	public required IReadOnlyList<TalkDto> Upcoming { get; init; }

	/// <summary>
	/// Earlier talks grouped by year, newest first.
	/// </summary>
	public required IReadOnlyList<TalkYearDto> PastByYear { get; init; }

	/// <summary>
	/// Every topic talks are tagged with, the most frequent first.
	/// </summary>
	public required IReadOnlyList<TalkTopicDto> Topics { get; init; }

	/// <summary>
	/// Sessions offered to organisers, independent of any event.
	/// </summary>
	public required IReadOnlyList<SpeakingSessionDto> Sessions { get; init; }
}

public record TalkYearDto(int Year, IReadOnlyList<TalkDto> Talks);

public record TalkTopicDto(string Name, string Slug, int Count);

public record SpeakingSessionDto(string Title, string? Summary, bool IsWorkshop, IReadOnlyList<string> Topics);

/// <summary>
/// One appearance: a talk or workshop at an event on a day.
/// </summary>
public record TalkDto
{
	/// <summary>
	/// The session title; <c>null</c> when only the appearance is known.
	/// </summary>
	public string? Title { get; init; }

	/// <summary>
	/// <see cref="Title"/>, or the event when the session is unknown.
	/// </summary>
	public required string DisplayTitle { get; init; }

	public required string Event { get; init; }

	public string? EventUrl { get; init; }

	/// <summary>
	/// "City, Country", or "Online".
	/// </summary>
	public required string Location { get; init; }

	public bool IsOnline { get; init; }

	public required DateOnly Date { get; init; }

	/// <summary>
	/// Only the month is known, so the day should not be shown.
	/// </summary>
	public bool DateIsApproximate { get; init; }

	public string? Abstract { get; init; }

	public required IReadOnlyList<string> Topics { get; init; }

	public string? SlidesUrl { get; init; }

	public string? RecordingUrl { get; init; }

	public string? CodeUrl { get; init; }
}
