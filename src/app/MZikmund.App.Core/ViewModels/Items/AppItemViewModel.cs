using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using MZikmund.DataContracts.Apps;
using MZikmund.Services.Localization;

namespace MZikmund.ViewModels.Items;

public sealed class AppItemViewModel
{
	private ImageSource? _icon;

	public AppItemViewModel(AppDto app, Uri webRoot)
	{
		App = app;
		IconUri = app.IconUrl is { } iconUrl ? new Uri(webRoot, iconUrl.TrimStart('/')) : null;
		PageUri = new Uri(webRoot, app.PageUrl.TrimStart('/'));
		LiveDemoUri = Uri.TryCreate(app.LiveDemoUrl, UriKind.Absolute, out var demo) ? demo : null;
		StoreLinks = app.StoreLinks
			.Where(link => Uri.TryCreate(link.Url, UriKind.Absolute, out _))
			.Select(link => new AppStoreLinkViewModel(link.Store, new Uri(link.Url)))
			.ToArray();
	}

	public AppDto App { get; }

	public string Name => App.Name;

	public string Tagline => App.Tagline;

	public string AccentColor => App.AccentColor;

	public string Monogram => App.Name[..1].ToUpperInvariant();

	public string Platforms => string.Join(" · ", App.Platforms);

	public Uri? IconUri { get; }

	public ImageSource? Icon => _icon ??= IconUri is { } uri ? new BitmapImage(uri) : null;

	public bool HasIcon => IconUri is not null;

	public Uri PageUri { get; }

	public Uri? LiveDemoUri { get; }

	public bool HasLiveDemo => LiveDemoUri is not null;

	public IReadOnlyList<AppStoreLinkViewModel> StoreLinks { get; }
}

public sealed class AppStoreLinkViewModel
{
	public AppStoreLinkViewModel(AppStoreKind store, Uri uri)
	{
		Store = store;
		Uri = uri;
	}

	public AppStoreKind Store { get; }

	public Uri Uri { get; }

	public string Label => Localizer.Instance.GetString(Store switch
	{
		AppStoreKind.Microsoft => "StoreMicrosoft",
		AppStoreKind.Apple => "StoreApple",
		AppStoreKind.GooglePlay => "StoreGooglePlay",
		_ => "StoreWeb",
	});
}
