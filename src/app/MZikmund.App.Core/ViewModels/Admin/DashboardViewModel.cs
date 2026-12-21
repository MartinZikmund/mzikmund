using System.Collections.ObjectModel;
using System.Globalization;
using MZikmund.Api.Client;
using MZikmund.DataContracts.Stats;
using MZikmund.Services.Localization;

namespace MZikmund.ViewModels.Admin;

public sealed record DashboardRangeOption(int Days, string Label)
{
	public override string ToString() => Label;
}

/// <param name="Fraction">Views relative to the busiest day, 0 to 1.</param>
public sealed record DashboardDayBar(DateOnly Date, long Views, long Visitors, double Fraction);

/// <param name="Fraction">Views relative to the most read post, 0 to 1.</param>
public sealed record DashboardTopPost(int Rank, Guid PostId, string Title, string RouteName, long Views, long Visitors, double Fraction);

/// <param name="Fraction">Posts relative to the busiest month, 0 to 1.</param>
public sealed record DashboardMonth(int Year, int Month, int PostCount, double Fraction);

/// <summary>
/// Admin dashboard: read counts, top posts, comments and the publishing calendar.
/// </summary>
public partial class DashboardViewModel : PageViewModel
{
	private static readonly int[] RangeDays = [7, 30, 90];

	private readonly IMZikmundApi _api;
	private readonly ILogger<DashboardViewModel> _logger;
	private readonly TimeProvider _timeProvider;
	private int _requestVersion;
	private bool _isConstructed;

	public DashboardViewModel(IMZikmundApi api, ILogger<DashboardViewModel> logger)
		: this(api, logger, TimeProvider.System)
	{
	}

	internal DashboardViewModel(IMZikmundApi api, ILogger<DashboardViewModel> logger, TimeProvider timeProvider)
	{
		_api = api ?? throw new ArgumentNullException(nameof(api));
		_logger = logger;
		_timeProvider = timeProvider;
		RangeOptions = RangeDays
			.Select(days => new DashboardRangeOption(
				days,
				string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("DashboardRangeFormat"), days)))
			.ToArray();

		// The first load happens in ViewLoaded, not here.
		SelectedRangeIndex = 1;
		_isConstructed = true;
	}

	public override string Title => Localizer.Instance.GetString("Dashboard");

	public IReadOnlyList<DashboardRangeOption> RangeOptions { get; }

	/// <summary>Index into <see cref="RangeOptions"/>, for the range RadioButtons.</summary>
	[ObservableProperty]
	public partial int SelectedRangeIndex { get; set; } = -1;

	public DashboardRangeOption SelectedRange { get; private set; } = null!;

	[ObservableProperty]
	public partial bool IsLoading { get; set; }

	[ObservableProperty]
	public partial bool HasError { get; set; }

	[ObservableProperty]
	public partial bool HasData { get; set; }

	[ObservableProperty]
	public partial DateOnly From { get; set; }

	[ObservableProperty]
	public partial DateOnly To { get; set; }

	[ObservableProperty]
	public partial long TotalViews { get; set; }

	[ObservableProperty]
	public partial long TotalVisitors { get; set; }

	[ObservableProperty]
	public partial long WebViews { get; set; }

	[ObservableProperty]
	public partial long WebVisitors { get; set; }

	[ObservableProperty]
	public partial long AppViews { get; set; }

	[ObservableProperty]
	public partial long AppVisitors { get; set; }

	[ObservableProperty]
	public partial int CommentCount { get; set; }

	public ObservableCollection<DashboardDayBar> DailyBars { get; } = new();

	public ObservableCollection<DashboardTopPost> TopPosts { get; } = new();

	public ObservableCollection<DashboardMonth> PublishingCalendar { get; } = new();

	partial void OnSelectedRangeIndexChanged(int value)
	{
		// RadioButtons reports -1 while its selection is cleared; keep the last range.
		if (value < 0 || value >= RangeOptions.Count)
		{
			return;
		}

		SelectedRange = RangeOptions[value];
		OnPropertyChanged(nameof(SelectedRange));
		if (_isConstructed)
		{
			_ = LoadAsync();
		}
	}

	public override async void ViewLoaded()
	{
		base.ViewLoaded();
		await RefreshAsync();
	}

	[RelayCommand]
	private Task RefreshAsync() => LoadAsync();

	private async Task LoadAsync()
	{
		var version = ++_requestVersion;
		var to = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
		var from = to.AddDays(-(SelectedRange.Days - 1));

		IsLoading = true;
		HasError = false;
		try
		{
			var response = await _api.GetSiteStatsAsync(from, to);
			await response.EnsureSuccessfulAsync();
			if (version == _requestVersion)
			{
				Apply(response.Content!);
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Loading the dashboard failed");
			if (version == _requestVersion)
			{
				HasData = false;
				HasError = true;
			}
		}
		finally
		{
			if (version == _requestVersion)
			{
				IsLoading = false;
			}
		}
	}

	private void Apply(SiteStatsDto stats)
	{
		From = stats.From;
		To = stats.To;
		TotalViews = stats.Total.Views;
		TotalVisitors = stats.Total.Visitors;
		WebViews = stats.Web.Views;
		WebVisitors = stats.Web.Visitors;
		AppViews = stats.App.Views;
		AppVisitors = stats.App.Visitors;
		CommentCount = stats.CommentCount;

		var busiestDay = stats.Daily.Count == 0 ? 0 : stats.Daily.Max(d => d.Views);
		Replace(DailyBars, stats.Daily.Select(d => new DashboardDayBar(d.Date, d.Views, d.Visitors, Fraction(d.Views, busiestDay))));

		var mostRead = stats.TopPosts.Count == 0 ? 0 : stats.TopPosts.Max(p => p.Views);
		Replace(TopPosts, stats.TopPosts.Select((p, i) => new DashboardTopPost(i + 1, p.PostId, p.Title, p.RouteName, p.Views, p.Visitors, Fraction(p.Views, mostRead))));

		var busiestMonth = stats.PublishingCalendar.Count == 0 ? 0 : stats.PublishingCalendar.Max(m => m.PostCount);
		Replace(PublishingCalendar, stats.PublishingCalendar.Select(m => new DashboardMonth(m.Year, m.Month, m.PostCount, Fraction(m.PostCount, busiestMonth))));

		HasData = true;
	}

	private static double Fraction(long value, long max) => max <= 0 ? 0 : (double)value / max;

	private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
	{
		target.Clear();
		foreach (var item in items)
		{
			target.Add(item);
		}
	}
}
