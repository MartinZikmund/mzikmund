namespace MZikmund.Web.Core.Features.Speaking;

public sealed record TalkTopic(string Name, string Slug, int Count);

public sealed record TalkYear(int Year, IReadOnlyList<Talk> Talks);

/// <summary>
/// Every talk, split and grouped, plus the active topic filter. The page renders all talks and
/// hides the ones that don't match, so the filter can be switched client-side without a reload.
/// </summary>
public sealed record SpeakingOverview(
	IReadOnlyList<Talk> Upcoming,
	IReadOnlyList<TalkYear> PastByYear,
	IReadOnlyList<TalkTopic> Topics,
	TalkTopic? SelectedTopic,
	IReadOnlyList<SpeakingSession> Sessions)
{
	public int TotalTalks => Upcoming.Count + PastByYear.Sum(year => year.Talks.Count);

	public IReadOnlyList<Talk> VisibleUpcoming => Upcoming.Where(Matches).ToArray();

	public IReadOnlyList<TalkYear> VisiblePastByYear => PastByYear
		.Select(year => year with { Talks = year.Talks.Where(Matches).ToArray() })
		.Where(year => year.Talks.Count > 0)
		.ToArray();

	public int ShownTalks => VisibleUpcoming.Count + VisiblePastByYear.Sum(year => year.Talks.Count);

	public bool Matches(Talk talk) =>
		SelectedTopic is null || talk.Topics.Any(topic => SpeakingOverviewBuilder.ToSlug(topic) == SelectedTopic.Slug);
}
