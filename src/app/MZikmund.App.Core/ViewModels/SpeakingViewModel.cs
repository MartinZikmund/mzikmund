using System.Collections.ObjectModel;
using MZikmund.Api.Client;
using MZikmund.DataContracts.Speaking;
using MZikmund.Services.Launching;
using MZikmund.Services.Localization;
using MZikmund.ViewModels.Items;

namespace MZikmund.ViewModels;

/// <summary>
/// Upcoming and past talks with a topic filter, plus the sessions offered to organisers.
/// </summary>
public sealed partial class SpeakingViewModel : PageViewModel
{
	private readonly IMZikmundApi _api;
	private readonly ILauncherService _launcher;
	private readonly ILogger<SpeakingViewModel> _logger;
	private TalkItemViewModel[] _allUpcoming = [];
	private TalkYearViewModel[] _allPast = [];

	public SpeakingViewModel(IMZikmundApi api, ILauncherService launcher, ILogger<SpeakingViewModel> logger)
	{
		_api = api;
		_launcher = launcher;
		_logger = logger;
	}

	public override string Title => Localizer.Instance.GetString("Speaking");

	public string Lead => Localizer.Instance.GetString("SpeakingLead");

	public ObservableCollection<TalkTopicFilterViewModel> Topics { get; } = new();

	public ObservableCollection<TalkItemViewModel> Upcoming { get; } = new();

	public ObservableCollection<TalkYearViewModel> PastByYear { get; } = new();

	public ObservableCollection<SpeakingSessionDto> Sessions { get; } = new();

	public bool HasUpcoming => Upcoming.Count > 0;

	public bool HasPast => PastByYear.Count > 0;

	public bool HasSessions => Sessions.Count > 0;

	public bool HasTopics => Topics.Count > 1;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty), nameof(HasContent))]
	public partial bool IsLoading { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty), nameof(HasContent))]
	public partial bool HasError { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty), nameof(HasContent))]
	public partial bool IsLoaded { get; private set; }

	public bool HasContent => IsLoaded && !IsLoading && !HasError && (_allUpcoming.Length > 0 || _allPast.Length > 0);

	public bool IsEmpty => IsLoaded && !IsLoading && !HasError && _allUpcoming.Length == 0 && _allPast.Length == 0;

	public TalkTopicFilterViewModel? SelectedTopic => Topics.FirstOrDefault(topic => topic.IsSelected);

	public override async void ViewNavigatedTo(object? parameter)
	{
		base.ViewNavigatedTo(parameter);
		if (!IsLoaded && !IsLoading)
		{
			await RefreshAsync();
		}
	}

	/// <summary>
	/// Shows only the talks tagged with the topic; the "all" filter shows everything.
	/// </summary>
	public void SelectTopic(TalkTopicFilterViewModel topic)
	{
		foreach (var candidate in Topics)
		{
			candidate.IsSelected = candidate == topic;
		}

		ApplyFilter();
		OnPropertyChanged(nameof(SelectedTopic));
	}

	[RelayCommand]
	private async Task RefreshAsync()
	{
		IsLoading = true;
		HasError = false;
		try
		{
			var response = await _api.GetSpeakingAsync();
			if (response.Content is { } speaking)
			{
				Show(speaking);
				IsLoaded = true;
			}
			else
			{
				_logger.LogWarning(response.Error, "Loading talks returned {StatusCode}", response.StatusCode);
				HasError = !IsLoaded;
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Loading talks failed");
			HasError = !IsLoaded;
		}
		finally
		{
			IsLoading = false;
		}
	}

	[RelayCommand]
	private async Task OpenLinkAsync(Uri? uri)
	{
		if (uri is not null)
		{
			await _launcher.LaunchAsync(uri);
		}
	}

	private void Show(SpeakingDto speaking)
	{
		_allUpcoming = speaking.Upcoming.Select(talk => new TalkItemViewModel(talk)).ToArray();
		_allPast = speaking.PastByYear
			.Select(year => new TalkYearViewModel(year.Year, year.Talks.Select(talk => new TalkItemViewModel(talk)).ToArray()))
			.ToArray();

		var selectedSlug = SelectedTopic?.Slug;
		Topics.Clear();
		var total = _allUpcoming.Length + _allPast.Sum(year => year.Talks.Count);
		Topics.Add(new TalkTopicFilterViewModel(null, Localizer.Instance.GetString("AllTalks"), total));
		foreach (var topic in speaking.Topics)
		{
			Topics.Add(new TalkTopicFilterViewModel(topic.Slug, topic.Name, topic.Count));
		}

		(Topics.FirstOrDefault(topic => topic.Slug == selectedSlug) ?? Topics[0]).IsSelected = true;

		Sessions.Clear();
		foreach (var session in speaking.Sessions)
		{
			Sessions.Add(session);
		}

		ApplyFilter();
		OnPropertyChanged(nameof(HasTopics));
		OnPropertyChanged(nameof(HasSessions));
		OnPropertyChanged(nameof(SelectedTopic));
	}

	private void ApplyFilter()
	{
		var slug = SelectedTopic?.Slug;

		Upcoming.Clear();
		foreach (var talk in _allUpcoming.Where(talk => slug is null || talk.HasTopic(slug)))
		{
			Upcoming.Add(talk);
		}

		PastByYear.Clear();
		foreach (var year in _allPast)
		{
			var talks = year.Talks.Where(talk => slug is null || talk.HasTopic(slug)).ToArray();
			if (talks.Length > 0)
			{
				PastByYear.Add(year with { Talks = talks });
			}
		}

		OnPropertyChanged(nameof(HasUpcoming));
		OnPropertyChanged(nameof(HasPast));
	}
}
