using System.Collections.ObjectModel;
using System.Text.Json;
using MZikmund.Api.Client;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Models.Dialogs;
using MZikmund.Services.Clipboard;
using MZikmund.Services.Dialogs;
using MZikmund.Services.Loading;
using MZikmund.Services.Localization;
using Refit;

namespace MZikmund.ViewModels.Admin;

public partial class ShortLinksManagerViewModel : PageViewModel
{
	private readonly IMZikmundApi _api;
	private readonly IDialogService _dialogService;
	private readonly ILoadingIndicator _loadingIndicator;
	private readonly IClipboardService _clipboard;
	private readonly ILogger<ShortLinksManagerViewModel> _logger;
	private ShortLink[] _allLinks = Array.Empty<ShortLink>();

	public ShortLinksManagerViewModel(
		IMZikmundApi api,
		IDialogService dialogService,
		ILoadingIndicator loadingIndicator,
		IClipboardService clipboard,
		ILogger<ShortLinksManagerViewModel> logger)
	{
		_api = api ?? throw new ArgumentNullException(nameof(api));
		_dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
		_loadingIndicator = loadingIndicator ?? throw new ArgumentNullException(nameof(loadingIndicator));
		_clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
		_logger = logger;
	}

	public override string Title => Localizer.Instance.GetString("ShortLinks");

	public ObservableCollection<ShortLink> Links { get; } = new();

	[ObservableProperty]
	public partial string SearchText { get; set; } = "";

	[ObservableProperty]
	public partial bool IsLoading { get; set; }

	[ObservableProperty]
	public partial bool HasError { get; set; }

	public bool HasItems => Links.Count > 0;

	public bool IsEmpty => !IsLoading && !HasError && Links.Count == 0;

	public string CountText => string.Format(
		System.Globalization.CultureInfo.CurrentCulture,
		Localizer.Instance.GetString("ShortLinkCountFormat"),
		_allLinks.Length);

	partial void OnSearchTextChanged(string value) => ApplyFilter();

	public override async void ViewLoaded()
	{
		base.ViewLoaded();
		await RefreshAsync();
	}

	[RelayCommand]
	private async Task RefreshAsync()
	{
		IsLoading = true;
		HasError = false;
		try
		{
			var links = await _api.GetShortLinksAsync();
			await links.EnsureSuccessfulAsync();
			_allLinks = links.Content ?? Array.Empty<ShortLink>();
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Loading short links failed");
			_allLinks = Array.Empty<ShortLink>();
			HasError = true;
		}
		finally
		{
			IsLoading = false;
			ApplyFilter();
			OnPropertyChanged(nameof(CountText));
		}
	}

	private void ApplyFilter()
	{
		var query = SearchText.Trim();
		Links.Clear();
		foreach (var link in _allLinks.Where(l => query.Length == 0 || Matches(l, query)))
		{
			Links.Add(link);
		}

		OnPropertyChanged(nameof(HasItems));
		OnPropertyChanged(nameof(IsEmpty));
	}

	private static bool Matches(ShortLink link, string query) =>
		link.Slug.Contains(query, StringComparison.OrdinalIgnoreCase) ||
		(link.TargetUrl?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
		(link.PostTitle?.Contains(query, StringComparison.CurrentCultureIgnoreCase) ?? false);

	[RelayCommand]
	private async Task AddLinkAsync()
	{
		AddOrUpdateShortLinkDialogViewModel viewModel = new();
		if (await _dialogService.ShowAsync(viewModel) != ContentDialogResult.Primary)
		{
			return;
		}

		await RunAndRefreshAsync(async () => await _api.AddShortLinkAsync(viewModel.ToShortLink()));
	}

	[RelayCommand]
	private async Task EditLinkAsync(ShortLink? link)
	{
		if (link is null)
		{
			return;
		}

		AddOrUpdateShortLinkDialogViewModel viewModel = new(link);
		var result = await _dialogService.ShowAsync(viewModel);
		if (result == ContentDialogResult.Primary)
		{
			await RunAndRefreshAsync(async () => await _api.UpdateShortLinkAsync(link.Id, viewModel.ToShortLink()));
		}
		else if (result == ContentDialogResult.Secondary)
		{
			await RunAndRefreshAsync(() => _api.DeleteShortLinkAsync(link.Id));
		}
	}

	[RelayCommand]
	private void CopyLink(ShortLink? link)
	{
		if (link is not null)
		{
			_clipboard.CopyText(link.ShortUrl);
		}
	}

	private async Task RunAndRefreshAsync(Func<Task<IApiResponse>> action)
	{
		using (_loadingIndicator.BeginLoading())
		{
			string? error = null;
			try
			{
				var response = await action();
				if (!response.IsSuccessStatusCode)
				{
					error = ReadProblemDetail((response.Error as ApiException)?.Content) ?? response.Error?.Message ?? response.StatusCode.ToString();
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Saving short link failed");
				error = ex.Message;
			}

			if (error is not null)
			{
				await _dialogService.ShowStatusMessageAsync(
					StatusMessageDialogType.Error,
					Localizer.Instance.GetString("SaveFailed"),
					error);
			}
		}

		await RefreshAsync();
	}

	// The API explains a rejected link (taken slug, invalid target) in a ProblemDetails body.
	private static string? ReadProblemDetail(string? body)
	{
		if (string.IsNullOrWhiteSpace(body))
		{
			return null;
		}

		try
		{
			using var document = JsonDocument.Parse(body);
			return document.RootElement.ValueKind == JsonValueKind.Object &&
				document.RootElement.TryGetProperty("detail", out var detail) &&
				detail.ValueKind == JsonValueKind.String
				? detail.GetString()
				: null;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
