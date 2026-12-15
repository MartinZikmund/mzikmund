using System.Globalization;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Services.Localization;
using MZikmund.ViewModels.Admin;

namespace MZikmund.Views.Admin;

public sealed partial class ShortLinksManagerView : ShortLinksManagerViewBase
{
	public ShortLinksManagerView() => InitializeComponent();

	public static string DisplayUrl(string shortUrl) =>
		shortUrl.Replace("https://", "", StringComparison.OrdinalIgnoreCase);

	public static string FormatTarget(string? targetUrl, string? postTitle) =>
		postTitle is null
			? targetUrl ?? ""
			: string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("ShortLinkPostFormat"), postTitle);

	public static string StatusCode(bool isPermanent) => isPermanent ? "301" : "302";

	public static string FormatClicks(long clickCount) =>
		string.Format(CultureInfo.CurrentCulture, Localizer.Instance.GetString("ShortLinkClicksFormat"), clickCount);

	private void LinkRow_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { Tag: ShortLink link })
		{
			ViewModel?.EditLinkCommand.Execute(link);
		}
	}

	private void CopyLink_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { Tag: ShortLink link })
		{
			ViewModel?.CopyLinkCommand.Execute(link);
		}
	}
}

public partial class ShortLinksManagerViewBase : PageBase<ShortLinksManagerViewModel>
{
}
