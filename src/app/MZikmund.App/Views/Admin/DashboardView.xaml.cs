using System.Collections.Specialized;
using System.Globalization;
using MZikmund.Services.Localization;
using MZikmund.ViewModels.Admin;

namespace MZikmund.Views.Admin;

public sealed partial class DashboardView : DashboardViewBase
{
	private const double ChartHeight = 160;
	private const double MonthBarMaxHeight = 64;

	private DashboardViewModel? _observed;

	public DashboardView()
	{
		InitializeComponent();
		Loading += (_, _) => ObserveDailyBars();
	}

	// UniformGridLayout only fills the row when it has exactly one column per day.
	private void ObserveDailyBars()
	{
		if (ViewModel is not { } viewModel || ReferenceEquals(viewModel, _observed))
		{
			return;
		}

		_observed = viewModel;
		viewModel.DailyBars.CollectionChanged += DailyBarsChanged;
		UpdateDailyColumns();
	}

	private void DailyBarsChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateDailyColumns();

	private void UpdateDailyColumns() =>
		DailyLayout.MaximumRowsOrColumns = Math.Max(1, _observed?.DailyBars.Count ?? 1);

	public static double DayBarHeight(double fraction) => BarHeight(fraction, ChartHeight);

	public static double MonthBarHeight(double fraction) => BarHeight(fraction, MonthBarMaxHeight);

	// Any non-zero value stays visible as a sliver.
	private static double BarHeight(double fraction, double max) =>
		fraction <= 0 ? 0 : Math.Max(2, Math.Round(fraction * max));

	public static string FormatNumber(long value) => value.ToString("N0", CultureInfo.CurrentCulture);

	public static string FormatCount(int value) => value.ToString("N0", CultureInfo.CurrentCulture);

	public static string FormatSplit(long web, long app) =>
		string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("DashboardSplitFormat"), web, app);

	public static string FormatDate(DateOnly date) =>
		date == default ? "" : date.ToString("d", CultureInfo.CurrentCulture);

	public static string FormatRange(DateOnly from, DateOnly to) =>
		from == default ? "" : $"{FormatDate(from)} – {FormatDate(to)} (UTC)";

	public static string FormatDay(DateOnly date, long views, long visitors) =>
		string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("DashboardDayFormat"), FormatDate(date), views, visitors);

	public static string FormatPostStats(long views, long visitors) =>
		string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("DashboardPostStatsFormat"), views, visitors);

	public static string FormatMonth(int month) =>
		CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(month);

	public static string FormatMonthPosts(int year, int month, int postCount) =>
		string.Format(
			CultureInfo.CurrentCulture,
			Localizer.Instance.GetString("DashboardMonthFormat"),
			new DateTime(year, month, 1).ToString("Y", CultureInfo.CurrentCulture),
			postCount);

	public static Visibility ShowWhenZero(long views) => views == 0 ? Visibility.Visible : Visibility.Collapsed;
}

public partial class DashboardViewBase : PageBase<DashboardViewModel>
{
}
