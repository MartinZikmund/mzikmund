using System.Globalization;
using MZikmund.ViewModels;

namespace MZikmund.Views;

public sealed partial class AppsView : AppsViewBase
{
	public AppsView()
	{
		this.InitializeComponent();
	}

	/// <summary>
	/// Paints the monogram tile in the app's brand color, given as <c>#rrggbb</c>.
	/// </summary>
	public static Brush ToBrush(string hex)
	{
		if (hex is ['#', .. var digits] && digits.Length == 6 &&
			uint.TryParse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
		{
			return new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
		}

		return new SolidColorBrush(Microsoft.UI.Colors.SlateGray);
	}

	private async void Link_Click(object sender, RoutedEventArgs e)
	{
		if (ViewModel is not null && sender is FrameworkElement { Tag: Uri uri })
		{
			await ViewModel.OpenLinkCommand.ExecuteAsync(uri);
		}
	}
}

public partial class AppsViewBase : PageBase<AppsViewModel>
{
}
