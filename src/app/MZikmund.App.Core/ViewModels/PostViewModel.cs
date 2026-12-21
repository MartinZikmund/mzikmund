using Microsoft.Extensions.Options;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.DataContracts.Blog;
using MZikmund.Services.Account;
using MZikmund.Services.Launching;
using MZikmund.Services.Navigation;
using MZikmund.Services.PostLinks;
using Launcher = Windows.System.Launcher;

namespace MZikmund.ViewModels;

public partial class PostViewModel : PageViewModel
{
	private readonly IMZikmundApi _api;
	private readonly IOptions<AppConfig> _appConfig;
	private readonly ILauncherService _launcher;
	private readonly INavigationService _navigationService;
	private readonly IUserService _userService;
	private readonly ILogger<PostViewModel> _logger;
	private Guid _postId;

	public PostViewModel(IMZikmundApi api, IOptions<AppConfig> appConfig, CommentsViewModel comments, ILauncherService launcher, INavigationService navigationService, IUserService userService, ILogger<PostViewModel> logger)
	{
		Comments = comments;
		_api = api;
		_appConfig = appConfig;
		_launcher = launcher;
		_navigationService = navigationService;
		_userService = userService;
		_logger = logger;
	}

	public CommentsViewModel Comments { get; }

	public override string Title => Post?.Title ?? "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Title))]
	[NotifyCanExecuteChangedFor(nameof(OpenInBrowserCommand))]
	public partial Post? Post { get; set; }

	[ObservableProperty]
	public partial Uri? EmbedUrl { get; set; }

	[ObservableProperty]
	public partial bool IsLoading { get; set; }

	[ObservableProperty]
	public partial bool HasError { get; set; }

	[ObservableProperty]
	public partial bool IsCommentsOpen { get; set; }

	private Uri WebRoot => new((_appConfig.Value.WebUrl ?? throw new InvalidOperationException("WebUrl is not set in configuration")).TrimEnd('/') + "/");

	public override void ViewNavigatedTo(object? parameter)
	{
		if (parameter is not Guid postId)
		{
			return;
		}

		_postId = postId;
		Post = null;
		IsLoading = true;
		HasError = false;
		IsCommentsOpen = false;

		// The embed renders the hero itself, so the page can start loading before the API answers.
		// The admin's own reads are not counted.
		var query = _userService.IsAdmin ? "?views=off" : "";
		EmbedUrl = new Uri(WebRoot, $"embed/post/{postId}{query}");
		_ = LoadPostAsync();

		// Loaded up front so the header can show the count before the panel opens.
		_ = Comments.LoadAsync(postId);
	}

	private async Task LoadPostAsync()
	{
		try
		{
			var postId = _postId;
			var response = await _api.GetPostAsync(postId);

			// The ViewModel outlives a single post; a late answer for the previous one must not win.
			if (postId == _postId)
			{
				Post = response.Content;
			}
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Loading post metadata failed");
		}
	}

	public void OnContentLoaded(bool isSuccess, int httpStatusCode = 0)
	{
		IsLoading = false;
		HasError = !isSuccess || httpStatusCode >= 400;
	}

	/// <summary>
	/// Decides whether the embed may load the link; anything else is handled here instead.
	/// </summary>
	/// <returns>True when the navigation should go ahead.</returns>
	public bool HandleLink(Uri uri)
	{
		if (EmbedUrl is not { } embedUrl)
		{
			return true;
		}

		var action = PostLinkClassifier.Classify(embedUrl, WebRoot, uri);
		switch (action.Kind)
		{
			case PostLinkKind.Allow:
				return true;
			case PostLinkKind.OpenPost:
				_ = OpenPostAsync(action.RouteName!, uri);
				break;
			case PostLinkKind.OpenExternal:
				_ = LaunchAsync(uri);
				break;
		}

		return false;
	}

	public async Task OpenPostAsync(string routeName, Uri fallback)
	{
		try
		{
			var response = await _api.GetPostByRouteNameAsync(routeName);
			if (response.Content is { } post)
			{
				_navigationService.Navigate<PostViewModel>(post.Id);
				return;
			}
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Resolving a linked post failed");
		}

		await LaunchAsync(fallback);
	}

	private async Task LaunchAsync(Uri uri)
	{
		try
		{
			await _launcher.LaunchAsync(uri);
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Opening a link from a post failed");
		}
	}

	public event EventHandler? ReloadRequested;

	[RelayCommand]
	private void Retry()
	{
		IsLoading = true;
		HasError = false;
		ReloadRequested?.Invoke(this, EventArgs.Empty);

		if (Post is null)
		{
			_ = LoadPostAsync();
		}
	}

	[RelayCommand]
	private void ToggleComments() => IsCommentsOpen = !IsCommentsOpen;

	private bool CanOpenInBrowser() => Post is not null;

	[RelayCommand(CanExecute = nameof(CanOpenInBrowser))]
	private async Task OpenInBrowserAsync() =>
		await Launcher.LaunchUriAsync(new Uri(WebRoot, $"blog/{Post!.RouteName}"));
}
