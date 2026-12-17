using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Models.Dialogs;
using MZikmund.Services.Account;
using MZikmund.Services.Clipboard;
using MZikmund.Services.Dialogs;
using MZikmund.Services.Loading;
using MZikmund.Services.Localization;
using MZikmund.Services.Navigation;
using MZikmund.Services.Timers;
using MZikmund.Shared.Blog;
using MZikmund.Shared.Extensions;
using MZikmund.ViewModels.Items;
using MZikmund.Web.Core.Services;
using Refit;
using Launcher = Windows.System.Launcher;

namespace MZikmund.ViewModels.Admin;

public partial class PostEditorViewModel : PageViewModel
{
	private readonly IMZikmundApi _api;
	private readonly IWindowShellProvider _windowShellProvider;
	private readonly IDialogService _dialogService;
	private readonly ILoadingIndicator _loadingIndicator;
	private readonly IPostContentProcessor _postContentProcessor;
	private readonly ITimerFactory _timerFactory;
	private readonly IClipboardService _clipboard;
	private readonly IOptions<AppConfig> _appConfig;
	private readonly ILogger<PostEditorViewModel> _logger;
	private readonly ILogger<MediaBrowserDialogViewModel> _mediaBrowserLogger;
	private DispatcherQueueTimer? _previewTimer;
	private DispatcherQueueTimer? _draftTimer;
	private DispatcherQueueTimer? _scheduleTimer;
	private DateTimeOffset? _serverPublishedDate;
	private readonly PreviewRefreshPolicy _previewRefresh = new(TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(1500));
	private bool _isDraftDirty;
	private bool _isPopulating;
	private int _editVersion;

	public PostEditorViewModel(
		IMZikmundApi api,
		IWindowShellProvider windowShellProvider,
		IDialogService dialogService,
		ILoadingIndicator loadingIndicator,
		IPostContentProcessor postContentProcessor,
		ITimerFactory timerFactory,
		IClipboardService clipboard,
		IOptions<AppConfig> appConfig,
		ILogger<PostEditorViewModel> logger,
		ILogger<MediaBrowserDialogViewModel> mediaBrowserLogger)
	{
		_api = api;
		_windowShellProvider = windowShellProvider;
		_dialogService = dialogService;
		_loadingIndicator = loadingIndicator;
		_postContentProcessor = postContentProcessor;
		_timerFactory = timerFactory;
		_clipboard = clipboard;
		_appConfig = appConfig;
		_logger = logger;
		_mediaBrowserLogger = mediaBrowserLogger;
	}

	public override string Title => string.IsNullOrWhiteSpace(PostTitle) ?
		Localizer.Instance.GetString("NewPost") :
		PostTitle;

	[ObservableProperty]
	public partial string PostContent { get; set; } = "";

	[ObservableProperty]
	public partial string PostRouteName { get; set; } = "";

	[ObservableProperty]
	public partial string Tags { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(Title))]
	public partial string PostTitle { get; set; } = "";

	[ObservableProperty]
	public partial string PostAbstract { get; set; } = "";

	[ObservableProperty]
	public partial string HtmlPreview { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CategoriesText))]
	public partial Category[] Categories { get; set; } = Array.Empty<Category>();

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsExistingPost))]
	[NotifyCanExecuteChangedFor(nameof(OpenPreviewCommand))]
	[NotifyCanExecuteChangedFor(nameof(CopyShortLinkCommand))]
	public partial PostAdmin? Post { get; set; } = null;

	/// <summary>Slug of the post's short link, as typed.</summary>
	[ObservableProperty]
	public partial string ShortLinkSlug { get; set; } = "";

	/// <summary>The short link that was just copied, without the scheme.</summary>
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(HasShortLinkText))]
	[NotifyPropertyChangedFor(nameof(ShortLinkCopiedText))]
	public partial string ShortLinkText { get; set; } = "";

	public bool HasShortLinkText => ShortLinkText.Length > 0;

	public string ShortLinkCopiedText => string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("ShortLinkCopiedFormat"), ShortLinkText);

	[ObservableProperty]
	public partial bool IsPublished { get; set; }

	// What the server last reported, so a failed save neither locks the toggle nor freezes the route.
	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(CanChangePublished))]
	[NotifyPropertyChangedFor(nameof(IsLive))]
	public partial bool IsPublishedOnServer { get; private set; }

	// The server has no way back from Published, so a live or scheduled post must not offer one.
	public bool CanChangePublished => !IsPublishedOnServer;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsLive))]
	public partial bool IsScheduled { get; private set; }

	[ObservableProperty]
	public partial string ScheduledCountdown { get; private set; } = "";

	public bool IsLive => IsPublishedOnServer && !IsScheduled;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(PublishDateValue))]
	public partial DateTimeOffset PublishDate { get; set; } = DateTimeOffset.Now;

	// CalendarDatePicker speaks DateTimeOffset? and writes back midnight; only a different day is an edit.
	public DateTimeOffset? PublishDateValue
	{
		get => PublishDate;
		set
		{
			if (value is { } date && date.Date != PublishDate.Date)
			{
				PublishDate = new DateTimeOffset(date.Date, PublishDate.Offset);
			}
		}
	}

	[ObservableProperty]
	public partial TimeSpan PublishTime { get; set; } = ToMinutes(DateTimeOffset.Now.TimeOfDay);

	[ObservableProperty]
	public partial int SelectionStart { get; set; }

	[ObservableProperty]
	public partial int SelectionLength { get; set; }

	[ObservableProperty]
	public partial string? HeroImageUrl { get; set; }

	[ObservableProperty]
	public partial string? HeroImageAlt { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(SaveStatusText))]
	public partial bool IsDirty { get; set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(SaveStatusText))]
	public partial DateTimeOffset? LastSavedAt { get; set; }

	[ObservableProperty]
	public partial bool IsLoadFailed { get; set; }

	public event EventHandler? UpdateSelectionRequested;

	public bool IsExistingPost => Post is { Id: var id } && id != Guid.Empty;

	public string SaveStatusText => IsDirty ?
		Localizer.Instance.GetString("UnsavedChanges") :
		LastSavedAt is { } savedAt ?
			string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("SavedAtFormat"), savedAt.ToLocalTime().ToString("t", CultureInfo.CurrentCulture)) :
			"";

	public string CategoriesText => Categories is null or { Length: 0 } ?
		Localizer.Instance.GetString("NoCategoriesSelected") :
		string.Join(", ", Categories.Select(c => c.DisplayName));

	partial void OnPostTitleChanged(string oldValue, string newValue)
	{
		// Renaming a live post must not silently break its URL, nor overwrite a hand-tuned route.
		if (!_isPopulating && !IsPublishedOnServer && PostRouteNames.FollowsTitle(PostRouteName, oldValue ?? ""))
		{
			PostRouteName = newValue.GenerateRouteName();
		}

		MarkDirty();
	}

	partial void OnPostContentChanged(string value)
	{
		_previewRefresh.NotifyEdit(DateTimeOffset.UtcNow);
		MarkDirty();
	}

	partial void OnPostRouteNameChanged(string value) => MarkDirty();

	partial void OnShortLinkSlugChanged(string value) => MarkDirty();

	partial void OnTagsChanged(string value) => MarkDirty();

	partial void OnPostAbstractChanged(string value) => MarkDirty();

	partial void OnCategoriesChanged(Category[] value) => MarkDirty();

	partial void OnIsPublishedChanged(bool value) => MarkDirty();

	partial void OnPublishDateChanged(DateTimeOffset value) => MarkDirty();

	partial void OnPublishTimeChanged(TimeSpan value) => MarkDirty();

	partial void OnHeroImageUrlChanged(string? value) => MarkDirty();

	partial void OnHeroImageAltChanged(string? value) => MarkDirty();

	private void MarkDirty()
	{
		if (_isPopulating)
		{
			return;
		}

		IsDirty = true;
		_isDraftDirty = true;
		_editVersion++;
	}

	private DateTimeOffset GetCombinedPublishDateTime() =>
		PostPublishDates.Combine(PublishDate.Date, PublishTime, TimeZoneInfo.Local);

	private Tag[] ParseTags() =>
		Tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			.Select(t => new Tag { DisplayName = t })
			.ToArray();

	[RelayCommand]
	private async Task PickCategoriesAsync()
	{
		var categoryPickerDialogViewModel = new CategoryPickerDialogViewModel(Categories.Select(c => c.Id).ToArray(), _api);
		var result = await _dialogService.ShowAsync(categoryPickerDialogViewModel);
		if (result == ContentDialogResult.Primary)
		{
			Categories = categoryPickerDialogViewModel.SelectedCategories.ToArray();
		}
	}

	private bool CanOpenPreview() => Post?.PreviewToken is not null;

	[RelayCommand(CanExecute = nameof(CanOpenPreview))]
	private async Task OpenPreviewAsync() =>
		await Launcher.LaunchUriAsync(new Uri(new Uri(_appConfig.Value.WebUrl!), "/blog/preview/" + Post?.PreviewToken));

	private bool CanCopyShortLink() => !string.IsNullOrEmpty(Post?.ShortLinkUrl);

	[RelayCommand(CanExecute = nameof(CanCopyShortLink))]
	private void CopyShortLink()
	{
		if (Post?.ShortLinkUrl is { Length: > 0 } url)
		{
			_clipboard.CopyText(url);
			ShortLinkText = url.Replace("https://", "", StringComparison.OrdinalIgnoreCase);
		}
	}

	[RelayCommand]
	private async Task SaveAsync()
	{
		if (Post is null)
		{
			return;
		}

		Post.Title = PostTitle;
		Post.RouteName = PostRouteName;
		Post.Abstract = PostAbstract;
		Post.Tags = ParseTags();
		Post.Categories = Categories;
		Post.IsPublished = IsPublished;
		Post.PublishedDate = GetCombinedPublishDateTime();
		Post.Content = PostContent;
		Post.HeroImageUrl = HeroImageUrl;
		Post.HeroImageAlt = HeroImageAlt;

		// A new article must come with its short link; older ones may still go without.
		var slug = ShortLinkRules.NormalizeSlug(ShortLinkSlug);
		if (slug.Length == 0 && !IsExistingPost)
		{
			await ShowSaveErrorAsync(Localizer.Instance.GetString("ShortLinkRequired"));
			return;
		}

		if (slug.Length > 0 && !ShortLinkRules.IsValidSlug(slug))
		{
			await ShowSaveErrorAsync(Localizer.Instance.GetString("ShortLinkInvalid"));
			return;
		}

		Post.ShortLinkSlug = slug.Length > 0 ? slug : null;

		var post = Post;
		var savedVersion = _editVersion;
		try
		{
			var response = IsExistingPost ?
				await _api.UpdatePostAsync(post.Id, post) :
				await _api.AddPostAsync(post);

			if (!response.IsSuccessStatusCode || response.Content is not { } savedPost)
			{
				var errorBody = (response.Error as ApiException)?.Content;
				await ShowSaveErrorAsync(ReadProblemDetail(errorBody) ?? errorBody ?? response.ReasonPhrase ?? $"{response.StatusCode}");
				return;
			}

			// Kept before anything else can fail: without it the next save would create a duplicate post.
			post.Id = savedPost.Id;
			OnPropertyChanged(nameof(IsExistingPost));
			if (savedPost.ShortLinkUrl is { Length: > 0 })
			{
				post.ShortLinkUrl = savedPost.ShortLinkUrl;
				if (_editVersion == savedVersion)
				{
					_isPopulating = true;
					ShortLinkSlug = savedPost.ShortLinkSlug ?? slug;
					_isPopulating = false;
				}
			}

			CopyShortLinkCommand.NotifyCanExecuteChanged();
			ApplyServerPublishState(savedPost.IsPublished, savedPost.PublishedDate);

			// Edits typed while the request was in flight are not part of this save.
			IsDirty = _editVersion != savedVersion;
			LastSavedAt = DateTimeOffset.Now;
		}
		catch (Exception ex) when (ex is ApiException or HttpRequestException or AuthenticationFailedException or TaskCanceledException)
		{
			_logger.LogError(ex, "Saving post failed");
			await ShowSaveErrorAsync(ex.Message);
			return;
		}

		await RefreshServerStateAsync(post, savedVersion);
	}

	// Picks up what the server decides on save (preview token, published state, the route it kept).
	private async Task RefreshServerStateAsync(PostAdmin post, int savedVersion)
	{
		try
		{
			var response = await _api.GetPostForAdminAsync(post.Id);
			if (!response.IsSuccessStatusCode || response.Content is not { } refreshed)
			{
				return;
			}

			post.PreviewToken = refreshed.PreviewToken;
			post.IsPublished = refreshed.IsPublished;
			ApplyServerPublishState(refreshed.IsPublished, refreshed.PublishedDate);
			OpenPreviewCommand.NotifyCanExecuteChanged();

			if (_editVersion == savedVersion)
			{
				_isPopulating = true;
				PostRouteName = refreshed.RouteName;
				IsPublished = refreshed.IsPublished;
				_isPopulating = false;
			}
		}
		catch (Exception ex) when (ex is ApiException or HttpRequestException or AuthenticationFailedException or TaskCanceledException)
		{
			_logger.LogWarning(ex, "Refreshing the saved post failed");
		}
	}

	// The API explains a rejected save (for example a taken short link) in a ProblemDetails body.
	private static string? ReadProblemDetail(string? body)
	{
		if (string.IsNullOrWhiteSpace(body))
		{
			return null;
		}

		try
		{
			using var document = System.Text.Json.JsonDocument.Parse(body);
			return document.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object &&
				document.RootElement.TryGetProperty("detail", out var detail) &&
				detail.ValueKind == System.Text.Json.JsonValueKind.String
				? detail.GetString()
				: null;
		}
		catch (System.Text.Json.JsonException)
		{
			return null;
		}
	}

	private Task<ContentDialogResult> ShowSaveErrorAsync(string detail) =>
		_dialogService.ShowStatusMessageAsync(
			StatusMessageDialogType.Error,
			Localizer.Instance.GetString("SaveFailed"),
			detail);

	[RelayCommand]
	private async Task BrowseImagesAsync()
	{
		var dialogViewModel = new MediaBrowserDialogViewModel(_api, _windowShellProvider, _appConfig, _mediaBrowserLogger, isImageMode: true);
		var result = await _dialogService.ShowAsync(dialogViewModel);

		if (result == ContentDialogResult.Primary && dialogViewModel.SelectedUrl != null)
		{
			HeroImageUrl = dialogViewModel.SelectedUrl.AbsoluteUri;
		}
	}

	[RelayCommand]
	private async Task InsertImageAsync()
	{
		var dialogViewModel = new MediaBrowserDialogViewModel(_api, _windowShellProvider, _appConfig, _mediaBrowserLogger, isImageMode: true);
		var result = await _dialogService.ShowAsync(dialogViewModel);

		if (result == ContentDialogResult.Primary && dialogViewModel.SelectedFile != null && dialogViewModel.SelectedUrl != null)
		{
			var altText = GetSelectedText();
			if (string.IsNullOrWhiteSpace(altText))
			{
				altText = dialogViewModel.SelectedFile.FileName;
			}

			var markdownImage = $"\r\r{MarkdownImage.Figure(altText, dialogViewModel.SelectedUrl.ToString())}\r\r";
			InsertTextAtCursor(markdownImage);
		}
	}

	[RelayCommand]
	private async Task InsertFileAsync()
	{
		var dialogViewModel = new MediaBrowserDialogViewModel(_api, _windowShellProvider, _appConfig, _mediaBrowserLogger, isImageMode: false);
		var result = await _dialogService.ShowAsync(dialogViewModel);

		if (result == ContentDialogResult.Primary && dialogViewModel.SelectedFile != null)
		{
			var fileUrl = GetPublicUrl(dialogViewModel.SelectedFile.BlobPath);

			var linkText = GetSelectedText();
			if (string.IsNullOrWhiteSpace(linkText))
			{
				linkText = dialogViewModel.SelectedFile.FileName;
			}

			InsertTextAtCursor($"[{linkText}]({fileUrl})");
		}
	}

	private void InsertTextAtCursor(string text)
	{
		if (string.IsNullOrEmpty(PostContent))
		{
			PostContent = text;
			SelectionStart = text.Length;
			SelectionLength = 0;
			UpdateSelectionRequested?.Invoke(this, EventArgs.Empty);
			return;
		}

		var insertPosition = Math.Max(0, Math.Min(SelectionStart, PostContent.Length));
		var selectionLength = Math.Max(0, Math.Min(SelectionLength, PostContent.Length - insertPosition));

		PostContent = PostContent[..insertPosition] + text + PostContent[(insertPosition + selectionLength)..];

		SelectionStart = insertPosition + text.Length;
		SelectionLength = 0;
		UpdateSelectionRequested?.Invoke(this, EventArgs.Empty);
	}

	private string GetSelectedText()
	{
		if (string.IsNullOrEmpty(PostContent) || SelectionLength == 0)
		{
			return string.Empty;
		}

		var insertPosition = Math.Max(0, Math.Min(SelectionStart, PostContent.Length));
		var selectionLength = Math.Max(0, Math.Min(SelectionLength, PostContent.Length - insertPosition));

		return selectionLength == 0 ? string.Empty : PostContent.Substring(insertPosition, selectionLength);
	}

	private string GetPublicUrl(string blobPath)
	{
		var cdnUrl = _appConfig.Value.CdnUrl.TrimEnd('/');
		return $"{cdnUrl}/files/{blobPath.TrimStart('/')}";
	}

	public override void ViewLoaded()
	{
		base.ViewLoaded();
		_previewTimer ??= CreateTimer(TimeSpan.FromMilliseconds(100), PreviewTimerOnTick);
		_previewTimer.Start();

		_draftTimer ??= CreateTimer(TimeSpan.FromSeconds(30), DraftTimerOnTick);
		_draftTimer.Start();

		_scheduleTimer ??= CreateTimer(TimeSpan.FromSeconds(1), ScheduleTimerOnTick);
		_scheduleTimer.Start();
	}

	private void ScheduleTimerOnTick(DispatcherQueueTimer sender, object args) => UpdateSchedule(DateTimeOffset.UtcNow);

	private void ApplyServerPublishState(bool isPublished, DateTimeOffset? publishedDate)
	{
		_serverPublishedDate = publishedDate;
		IsPublishedOnServer = isPublished;
		UpdateSchedule(DateTimeOffset.UtcNow);
	}

	public void UpdateSchedule(DateTimeOffset now)
	{
		IsScheduled = PostPublishDates.IsScheduled(IsPublishedOnServer, _serverPublishedDate, now);
		ScheduledCountdown = IsScheduled ? PublishCountdownText.Format(_serverPublishedDate!.Value - now) : "";
	}

	private DispatcherQueueTimer CreateTimer(TimeSpan interval, Windows.Foundation.TypedEventHandler<DispatcherQueueTimer, object> tick)
	{
		var timer = _timerFactory.CreateTimer();
		timer.Interval = interval;
		timer.Tick += tick;
		return timer;
	}

	private async void DraftTimerOnTick(DispatcherQueueTimer sender, object args) => await WriteDraftBackupAsync();

	private async Task WriteDraftBackupAsync()
	{
		if (Post is null || !_isDraftDirty)
		{
			return;
		}

		_isDraftDirty = false;

		var draft = new Post
		{
			Id = Post.Id,
			Title = PostTitle,
			RouteName = PostRouteName,
			Abstract = PostAbstract,
			Content = PostContent,
			Tags = ParseTags(),
			Categories = Categories,
			IsPublished = IsPublished,
			PublishedDate = GetCombinedPublishDateTime(),
			HeroImageUrl = HeroImageUrl,
			HeroImageAlt = HeroImageAlt
		};

		try
		{
			var serialized = JsonSerializer.Serialize(draft, DraftJsonContext.Default.Post);
			var fileName = $"{Post.Id}_{DateTime.UtcNow.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)}.txt";
			var draftFolder = await ApplicationData.Current.LocalFolder.CreateFolderAsync("Drafts", CreationCollisionOption.OpenIfExists);
			var draftFile = await draftFolder.CreateFileAsync(fileName, CreationCollisionOption.ReplaceExisting);
			await FileIO.WriteTextAsync(draftFile, serialized);
		}
		catch (Exception ex)
		{
			_isDraftDirty = true;
			_logger.LogWarning(ex, "Writing the local draft backup failed");
		}
	}

	private async void PreviewTimerOnTick(DispatcherQueueTimer sender, object args)
	{
		if (!_previewRefresh.TryBeginRender(DateTimeOffset.UtcNow))
		{
			return;
		}

		sender.Stop();
		try
		{
			var content = PostContent;
			HtmlPreview = await Task.Run(() => _postContentProcessor.ProcessPreviewAsync(content));
		}
		catch (Exception ex)
		{
			_logger.LogWarning(ex, "Rendering the preview failed");
		}
		finally
		{
			// The editor may have been left while rendering; its timer is then gone.
			if (_previewTimer == sender)
			{
				sender.Start();
			}
		}
	}

	public override async void ViewNavigatedTo(object? parameter)
	{
		using var _ = _loadingIndicator.BeginLoading();
		var postId = parameter is Guid id ? id : Guid.Empty;

		if (postId == Guid.Empty)
		{
			Post = new PostAdmin();
			PopulateInfo(Post);
			return;
		}

		try
		{
			var response = await _api.GetPostForAdminAsync(postId);
			if (response.IsSuccessStatusCode && response.Content is { } post)
			{
				Post = post;
				PopulateInfo(post);
				return;
			}

			_logger.LogError("Loading post {PostId} failed: {Status}", postId, response.StatusCode);
		}
		catch (Exception ex) when (ex is ApiException or HttpRequestException or AuthenticationFailedException or TaskCanceledException)
		{
			_logger.LogError(ex, "Loading post {PostId} failed", postId);
		}

		IsLoadFailed = true;
	}

	public override void ViewUnloaded()
	{
		base.ViewUnloaded();
		if (_previewTimer != null)
		{
			_previewTimer.Stop();
			_previewTimer.Tick -= PreviewTimerOnTick;
			_previewTimer = null;
		}

		if (_draftTimer != null)
		{
			_draftTimer.Stop();
			_draftTimer.Tick -= DraftTimerOnTick;
			_draftTimer = null;
		}

		if (_scheduleTimer != null)
		{
			_scheduleTimer.Stop();
			_scheduleTimer.Tick -= ScheduleTimerOnTick;
			_scheduleTimer = null;
		}

		// The timer can be up to 30 seconds behind the last keystroke.
		_ = WriteDraftBackupAsync();
	}

	private void PopulateInfo(Post post)
	{
		ArgumentNullException.ThrowIfNull(post);

		_isPopulating = true;
		try
		{
			Tags = string.Join(", ", post.Tags.Select(t => t.DisplayName));
			Categories = post.Categories.ToArray();
			PostTitle = post.Title;
			PostRouteName = post.RouteName;
			ShortLinkSlug = post.ShortLinkSlug ?? "";
			PostAbstract = post.Abstract;
			HeroImageUrl = post.HeroImageUrl;
			HeroImageAlt = post.HeroImageAlt;
			IsPublished = post.IsPublished;
			ApplyServerPublishState(post.IsPublished, post.PublishedDate);

			PostContent = post.Content;

			var publishedDate = (post.PublishedDate ?? DateTimeOffset.Now).ToLocalTime();
			PublishDate = publishedDate;
			PublishTime = ToMinutes(publishedDate.TimeOfDay);
		}
		finally
		{
			_isPopulating = false;
		}

		IsDirty = false;
		_previewRefresh.RequestImmediate();
	}

	// TimePicker has minute precision and writes a truncated value back, which must not count as an edit.
	private static TimeSpan ToMinutes(TimeSpan time) => new(time.Hours, time.Minutes, 0);

	public void SetSelection(int selectionStart, int selectionLength)
	{
		SelectionStart = selectionStart;
		SelectionLength = selectionLength;
	}
}
