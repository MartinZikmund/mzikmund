using System.Collections.ObjectModel;
using Microsoft.Extensions.Options;
using MZikmund.Api.Client;
using MZikmund.Business.Models;
using MZikmund.Services.Launching;
using MZikmund.Services.Localization;
using MZikmund.ViewModels.Items;

namespace MZikmund.ViewModels;

/// <summary>
/// The apps from the website's Apps section, with their store links and live demos.
/// </summary>
public sealed partial class AppsViewModel : PageViewModel
{
	private readonly IMZikmundApi _api;
	private readonly ILauncherService _launcher;
	private readonly IOptions<AppConfig> _appConfig;
	private readonly ILogger<AppsViewModel> _logger;

	public AppsViewModel(IMZikmundApi api, ILauncherService launcher, IOptions<AppConfig> appConfig, ILogger<AppsViewModel> logger)
	{
		_api = api;
		_launcher = launcher;
		_appConfig = appConfig;
		_logger = logger;
	}

	public override string Title => Localizer.Instance.GetString("Apps");

	public string Lead => Localizer.Instance.GetString("AppsLead");

	public ObservableCollection<AppItemViewModel> Apps { get; } = new();

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty))]
	public partial bool IsLoading { get; private set; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsEmpty))]
	public partial bool HasError { get; private set; }

	public bool IsEmpty => !IsLoading && !HasError && Apps.Count == 0;

	private Uri WebRoot => new((_appConfig.Value.WebUrl ?? throw new InvalidOperationException("WebUrl is not set in configuration")).TrimEnd('/') + "/");

	public override async void ViewNavigatedTo(object? parameter)
	{
		base.ViewNavigatedTo(parameter);
		if (Apps.Count == 0 && !IsLoading)
		{
			await RefreshAsync();
		}
	}

	[RelayCommand]
	private async Task RefreshAsync()
	{
		IsLoading = true;
		HasError = false;
		try
		{
			var response = await _api.GetAppsAsync();
			if (response.Content is { } apps)
			{
				Apps.Clear();
				foreach (var app in apps)
				{
					Apps.Add(new AppItemViewModel(app, WebRoot));
				}
			}
			else
			{
				_logger.LogWarning(response.Error, "Loading apps returned {StatusCode}", response.StatusCode);
				HasError = Apps.Count == 0;
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Loading apps failed");
			HasError = Apps.Count == 0;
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
}
