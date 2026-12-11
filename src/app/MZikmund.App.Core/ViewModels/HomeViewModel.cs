using System.Collections.ObjectModel;
using MZikmund.Api.Client;
using MZikmund.Services.Localization;
using MZikmund.Services.Navigation;
using MZikmund.ViewModels.Items;
using MZikmund.Web.Core.Services;
using Launcher = Windows.System.Launcher;

namespace MZikmund.ViewModels;

public partial class HomeViewModel : PageViewModel
{
	private const int LatestCount = 3;

	private readonly IMZikmundApi _api;
	private readonly IMarkdownConverter _markdownConverter;
	private readonly INavigationService _navigationService;
	private readonly ILogger<HomeViewModel> _logger;
	private bool _hasLoaded;

	public HomeViewModel(
		IMZikmundApi api,
		IMarkdownConverter markdownConverter,
		INavigationService navigationService,
		ILogger<HomeViewModel> logger)
	{
		_api = api;
		_markdownConverter = markdownConverter;
		_navigationService = navigationService;
		_logger = logger;
	}

	public override string Title => Localizer.Instance.GetString("Home");

	/// <summary>
	/// Gets the newest post, which leads the section the way the site's home page does.
	/// </summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasPosts))]
	public partial PostListItemViewModel? LeadPost { get; set; }

	public bool HasPosts => LeadPost is not null;

	/// <summary>
	/// Gets the posts that share the row under <see cref="LeadPost"/>.
	/// </summary>
	public ObservableCollection<PostListItemViewModel> MorePosts { get; } = new();

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasVideos))]
	public partial VideoCardViewModel? LeadVideo { get; set; }

	public bool HasVideos => LeadVideo is not null;

	public ObservableCollection<VideoCardViewModel> MoreVideos { get; } = new();

	[ObservableProperty]
	public partial bool IsLoadingPosts { get; set; }

	[ObservableProperty]
	public partial bool HasPostsError { get; set; }

	public override async void ViewNavigatedTo(object? parameter)
	{
		base.ViewNavigatedTo(parameter);
		if (_hasLoaded)
		{
			return;
		}

		_hasLoaded = true;
		await Task.WhenAll(LoadPostsAsync(), LoadVideosAsync());
	}

	[RelayCommand]
	private async Task LoadPostsAsync()
	{
		IsLoadingPosts = true;
		HasPostsError = false;
		try
		{
			var response = await _api.GetPostsAsync(1);
			if (response.Content is { } content)
			{
				var posts = content.Data.Take(LatestCount).Select(post => new PostListItemViewModel(post, _markdownConverter)).ToArray();
				LeadPost = posts.FirstOrDefault();
				MorePosts.Clear();
				foreach (var post in posts.Skip(1))
				{
					MorePosts.Add(post);
				}
			}
			else
			{
				_logger.LogWarning("Loading latest posts returned {StatusCode}", response.StatusCode);
				HasPostsError = true;
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Loading latest posts failed");
			HasPostsError = true;
		}
		finally
		{
			IsLoadingPosts = false;
		}
	}

	private async Task LoadVideosAsync()
	{
		try
		{
			var response = await _api.GetLatestVideosAsync(LatestCount);
			if (response.Content is { } videos)
			{
				var cards = videos.Take(LatestCount).Select(video => new VideoCardViewModel(video)).ToArray();
				LeadVideo = cards.FirstOrDefault();
				MoreVideos.Clear();
				foreach (var card in cards.Skip(1))
				{
					MoreVideos.Add(card);
				}
			}
		}
		catch (Exception ex)
		{
			// Videos are a bonus strip; the page stays useful without them.
			_logger.LogWarning(ex, "Loading latest videos failed");
		}
	}

	public void OpenPost(Guid postId) => _navigationService.Navigate<PostViewModel>(postId);

	public static async Task OpenVideoAsync(VideoCardViewModel video)
	{
		if (video.Url is { } url)
		{
			await Launcher.LaunchUriAsync(url);
		}
	}

	[RelayCommand]
	private void BrowseBlog() => _navigationService.Navigate<BlogViewModel>();

	[RelayCommand]
	private void BrowseVideos() => _navigationService.Navigate<VideosViewModel>();

	[RelayCommand]
	private void BrowseApps() => _navigationService.Navigate<AppsViewModel>();

	[RelayCommand]
	private void BrowseContact() => _navigationService.Navigate<ContactViewModel>();

	[RelayCommand]
	private static async Task OpenLinkAsync(string? url)
	{
		if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
		{
			await Launcher.LaunchUriAsync(uri);
		}
	}
}
