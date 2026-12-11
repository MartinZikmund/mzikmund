using System.Collections.ObjectModel;
using System.Globalization;
using Microsoft.Extensions.Options;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.DataContracts.Search;
using MZikmund.Services.Launching;
using MZikmund.Services.Localization;
using MZikmund.Services.Navigation;
using MZikmund.ViewModels.Items;

namespace MZikmund.ViewModels;

/// <summary>
/// Site search over posts, apps, tags and categories, grouped the way the website groups them.
/// </summary>
public sealed partial class SearchViewModel : PageViewModel
{
	/// <summary>
	/// The API's own cap, so one request brings everything worth scrolling through.
	/// </summary>
	public const int ResultLimit = 50;

	private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(300);

	private readonly IMZikmundApi _api;
	private readonly INavigationService _navigationService;
	private readonly ILauncherService _launcher;
	private readonly IOptions<AppConfig> _appConfig;
	private readonly ILogger<SearchViewModel> _logger;
	private int _generation;
	private CancellationTokenSource? _typingPause;

	public SearchViewModel(
		IMZikmundApi api,
		INavigationService navigationService,
		ILauncherService launcher,
		IOptions<AppConfig> appConfig,
		ILogger<SearchViewModel> logger)
	{
		_api = api;
		_navigationService = navigationService;
		_launcher = launcher;
		_appConfig = appConfig;
		_logger = logger;
	}

	public override string Title => Localizer.Instance.GetString("Search");

	public string Lead => Localizer.Instance.GetString("SearchLead");

	[ObservableProperty]
	public partial string Query { get; set; } = "";

	public ObservableCollection<SearchResultItemViewModel> Posts { get; } = new();

	public ObservableCollection<SearchResultItemViewModel> Apps { get; } = new();

	public ObservableCollection<SearchTopicItemViewModel> Topics { get; } = new();

	public bool HasPosts => Posts.Count > 0;

	public bool HasApps => Apps.Count > 0;

	public bool HasTopics => Topics.Count > 0;

	public bool HasResults => HasPosts || HasApps || HasTopics;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsIdle))]
	public partial bool IsLoading { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsIdle))]
	public partial bool HasError { get; private set; }

	/// <summary>
	/// Gets the query the shown results belong to; <c>null</c> before the first search.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty), nameof(IsIdle))]
	public partial string? SearchedQuery { get; private set; }

	[ObservableProperty]
	public partial string StatusText { get; private set; } = "";

	public bool IsIdle => SearchedQuery is null && !IsLoading && !HasError;

	public bool IsEmpty => SearchedQuery is not null && !IsLoading && !HasError && !HasResults;

	public override void ViewNavigatedTo(object? parameter)
	{
		base.ViewNavigatedTo(parameter);
		if (parameter is string query && !string.IsNullOrWhiteSpace(query))
		{
			Query = query;
			_ = SearchCommand.ExecuteAsync(null);
		}
	}

	/// <summary>
	/// Searches once typing stops for a moment, so every keystroke does not hit the API.
	/// </summary>
	public async Task SearchAfterTypingPauseAsync()
	{
		_typingPause?.Cancel();
		var pause = _typingPause = new();
		try
		{
			await Task.Delay(TypingPause, pause.Token);
		}
		catch (OperationCanceledException)
		{
			return;
		}

		await SearchCommand.ExecuteAsync(null);
	}

	public async Task OpenResultAsync(SearchResultItemViewModel item)
	{
		if (item.Result is { Kind: SearchResultKind.Post, Id: { } postId })
		{
			_navigationService.Navigate<PostViewModel>(postId);
			return;
		}

		await OpenOnWebsiteAsync(item.Result.Url);
	}

	// The app has no tag or category list of its own yet, so topics open on the website.
	public Task OpenTopicAsync(SearchTopicItemViewModel topic) => OpenOnWebsiteAsync(topic.Topic.Url);

	[RelayCommand(AllowConcurrentExecutions = true)]
	private async Task SearchAsync()
	{
		_typingPause?.Cancel();
		var generation = ++_generation;
		var query = Query.Trim();

		if (query.Length == 0)
		{
			Clear();
			SearchedQuery = null;
			HasError = false;
			IsLoading = false;
			StatusText = "";
			return;
		}

		HasError = false;
		IsLoading = true;
		try
		{
			var response = await _api.SearchAsync(query, ResultLimit);
			if (generation != _generation)
			{
				return;
			}

			Clear();
			if (response.Content is { } content)
			{
				Show(content);
				SearchedQuery = query;
				StatusText = FormatStatus(content.TotalCount, content.Query);
			}
			else
			{
				_logger.LogWarning(response.Error, "Search for {Query} returned {StatusCode}", query, response.StatusCode);
				Fail();
			}
		}
		catch (Exception ex)
		{
			if (generation != _generation)
			{
				return;
			}

			_logger.LogError(ex, "Search for {Query} failed", query);
			Clear();
			Fail();
		}
		finally
		{
			if (generation == _generation)
			{
				IsLoading = false;
			}
		}
	}

	private void Show(SearchResponse content)
	{
		foreach (var result in content.Results)
		{
			var target = result.Kind == SearchResultKind.App ? Apps : Posts;
			target.Add(new SearchResultItemViewModel(result));
		}

		foreach (var topic in content.Topics)
		{
			Topics.Add(new SearchTopicItemViewModel(topic));
		}

		NotifyGroupsChanged();
	}

	private void Fail()
	{
		SearchedQuery = null;
		StatusText = "";
		HasError = true;
	}

	private void Clear()
	{
		Posts.Clear();
		Apps.Clear();
		Topics.Clear();
		NotifyGroupsChanged();
	}

	private void NotifyGroupsChanged()
	{
		OnPropertyChanged(nameof(HasPosts));
		OnPropertyChanged(nameof(HasApps));
		OnPropertyChanged(nameof(HasTopics));
		OnPropertyChanged(nameof(HasResults));
		OnPropertyChanged(nameof(IsEmpty));
	}

	private static string FormatStatus(int count, string query) => count == 1 ?
		string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("SearchResultCountOneFormat"), query) :
		string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("SearchResultCountFormat"), count, query);

	private async Task OpenOnWebsiteAsync(string relativeUrl)
	{
		var webUrl = _appConfig.Value.WebUrl ?? throw new InvalidOperationException("WebUrl is not set in configuration");
		await _launcher.LaunchAsync(new Uri(new Uri(webUrl.TrimEnd('/') + "/"), relativeUrl.TrimStart('/')));
	}
}
