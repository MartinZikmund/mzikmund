using MZikmund.DataContracts.Speaking;

namespace MZikmund.Web.Core.Features.Speaking;

public static class SpeakingDtoMapper
{
	/// <summary>
	/// Maps every talk, ignoring the overview's topic filter: API clients filter on their own.
	/// </summary>
	public static SpeakingDto ToDto(SpeakingOverview overview) => new()
	{
		Upcoming = overview.Upcoming.Select(ToDto).ToArray(),
		PastByYear = overview.PastByYear.Select(year => new TalkYearDto(year.Year, year.Talks.Select(ToDto).ToArray())).ToArray(),
		Topics = overview.Topics.Select(topic => new TalkTopicDto(topic.Name, topic.Slug, topic.Count)).ToArray(),
		Sessions = overview.Sessions.Select(session => new SpeakingSessionDto(session.Title, session.Summary, session.IsWorkshop, session.Topics)).ToArray(),
	};

	public static TalkDto ToDto(Talk talk) => new()
	{
		Title = talk.Title,
		DisplayTitle = talk.DisplayTitle,
		Event = talk.Event,
		EventUrl = talk.EventUrl,
		Location = talk.Location,
		IsOnline = talk.IsOnline,
		Date = talk.Date,
		DateIsApproximate = talk.DateIsApproximate,
		Abstract = talk.Abstract,
		Topics = talk.Topics,
		SlidesUrl = talk.SlidesUrl,
		RecordingUrl = talk.RecordingUrl,
		CodeUrl = talk.CodeUrl,
	};
}
