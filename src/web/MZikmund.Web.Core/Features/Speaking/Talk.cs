namespace MZikmund.Web.Core.Features.Speaking;

/// <summary>One appearance: a talk or workshop given at a specific event on a specific day.</summary>
public sealed record Talk
{
	/// <summary>Null when only the appearance is known, not which session was given.</summary>
	public string? Title { get; init; }

	public required string Event { get; init; }

	public string? EventUrl { get; init; }

	public string? City { get; init; }

	public string? Country { get; init; }

	public bool IsOnline { get; init; }

	public required DateOnly Date { get; init; }

	/// <summary>Only the month is known, so the day is not shown.</summary>
	public bool DateIsApproximate { get; init; }

	public string? Abstract { get; init; }

	public IReadOnlyList<string> Topics { get; init; } = [];

	public string? SlidesUrl { get; init; }

	public string? RecordingUrl { get; init; }

	public string? CodeUrl { get; init; }

	/// <summary>A note for the editor about what still needs checking. Never rendered.</summary>
	public string? Todo { get; init; }

	public string DisplayTitle => Title ?? Event;

	public string Location => IsOnline
		? "Online"
		: string.Join(", ", new[] { City, Country }.Where(part => !string.IsNullOrWhiteSpace(part)));
}
