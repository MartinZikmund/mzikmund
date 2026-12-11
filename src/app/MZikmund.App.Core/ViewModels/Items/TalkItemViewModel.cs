using System.Globalization;
using MZikmund.DataContracts.Speaking;
using MZikmund.Shared.Speaking;

namespace MZikmund.ViewModels.Items;

public sealed class TalkItemViewModel
{
	public TalkItemViewModel(TalkDto talk)
	{
		Talk = talk;
		DateText = talk.Date.ToString(talk.DateIsApproximate ? "MMM yyyy" : "MMM d, yyyy", CultureInfo.InvariantCulture);
		EventUri = ToUri(talk.EventUrl);
		SlidesUri = ToUri(talk.SlidesUrl);
		RecordingUri = ToUri(talk.RecordingUrl);
		CodeUri = ToUri(talk.CodeUrl);
	}

	public TalkDto Talk { get; }

	public string Title => Talk.DisplayTitle;

	/// <summary>
	/// Gets the event line under the title; empty when the title already is the event.
	/// </summary>
	public string Event => Talk.Title is null ? "" : Talk.Event;

	public bool HasEvent => Event.Length > 0;

	public string Meta => string.Join(" · ", new[] { DateText, Talk.Location }.Where(part => !string.IsNullOrEmpty(part)));

	public string DateText { get; }

	public string Abstract => Talk.Abstract ?? "";

	public bool HasAbstract => !string.IsNullOrWhiteSpace(Talk.Abstract);

	public Uri? EventUri { get; }

	public bool HasEventLink => EventUri is not null;

	public Uri? SlidesUri { get; }

	public bool HasSlides => SlidesUri is not null;

	public Uri? RecordingUri { get; }

	public bool HasRecording => RecordingUri is not null;

	public Uri? CodeUri { get; }

	public bool HasCode => CodeUri is not null;

	public bool HasLinks => HasEventLink || HasSlides || HasRecording || HasCode;

	public bool HasTopic(string slug) => Talk.Topics.Any(topic => TalkTopicSlug.From(topic) == slug);

	private static Uri? ToUri(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) ? uri : null;
}

public sealed record TalkYearViewModel(int Year, IReadOnlyList<TalkItemViewModel> Talks)
{
	public string Heading => Year.ToString(CultureInfo.InvariantCulture);
}

public sealed partial class TalkTopicFilterViewModel : ObservableObject
{
	public TalkTopicFilterViewModel(string? slug, string name, int count)
	{
		Slug = slug;
		Name = name;
		Count = count;
	}

	/// <summary>
	/// Gets the topic's slug; <c>null</c> for the "all talks" filter.
	/// </summary>
	public string? Slug { get; }

	public string Name { get; }

	public int Count { get; }

	public string CountText => Count.ToString(CultureInfo.CurrentCulture);

	[ObservableProperty]
	public partial bool IsSelected { get; set; }
}
