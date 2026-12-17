using MZikmund.ViewModels;
using Uno.Extensions;

namespace MZikmund.Views;

public sealed partial class PostView : PostViewBase
{
	// Fully qualified: Uno 6.8 added a root-level WebView2 namespace that shadows the simple name.
	private readonly Microsoft.UI.Xaml.Controls.WebView2 _webView;
	private bool _isWebViewReady;

	// Bumped on every load and unload, so callbacks started by an earlier load can tell they are stale.
	private int _loadGeneration;

	public PostView()
	{
		InitializeComponent();
		WebViewContainer.Content = _webView = new Microsoft.UI.Xaml.Controls.WebView2();
		Loaded += PostView_Loaded;
		Unloaded += PostView_Unloaded;
	}

	private async void PostView_Loaded(object sender, RoutedEventArgs e)
	{
		if (ViewModel is null)
		{
			return;
		}

		_loadGeneration++;
		ViewModel.ReloadRequested += ViewModel_ReloadRequested;
		ViewModel.PropertyChanged += ViewModel_PropertyChanged;
		UpdateCommentsColumn();
		_webView.NavigationCompleted += WebView_NavigationCompleted;
		_webView.NavigationStarting += WebView_NavigationStarting;
		ActualThemeChanged += PostView_ActualThemeChanged;
		await InitializeWebViewAsync();
	}

	private async Task InitializeWebViewAsync()
	{
		var generation = _loadGeneration;
		try
		{
			await _webView.EnsureCoreWebView2Async();
			_isWebViewReady = true;
			if (generation != _loadGeneration)
			{
				return;
			}

			ApplyColorScheme();
			_webView.CoreWebView2.NewWindowRequested -= CoreWebView2_NewWindowRequested;
			_webView.CoreWebView2.NewWindowRequested += CoreWebView2_NewWindowRequested;
			NavigateToPost();
		}
		catch (Exception ex)
		{
			this.Log().LogError(ex, "Initializing the post WebView failed");
			if (generation == _loadGeneration)
			{
				ViewModel?.OnContentLoaded(isSuccess: false);
			}
		}
	}

	public Visibility PanelVisibility(bool isOpen, bool isAvailable) =>
		isOpen && isAvailable ? Visibility.Visible : Visibility.Collapsed;

	// The side panel only takes its column when it is open and the window is wide enough to share.
	private void UpdateCommentsColumn()
	{
		var isSideBySide = CommentsLayout.CurrentState?.Name == "Wide";
		CommentsColumn.Width = isSideBySide && ViewModel is { IsCommentsOpen: true } ? new GridLength(400) : new GridLength(0);
	}

	private void CommentsLayout_CurrentStateChanged(object sender, VisualStateChangedEventArgs e) => UpdateCommentsColumn();

	private void PostView_Unloaded(object sender, RoutedEventArgs e)
	{
		_loadGeneration++;
		_webView.NavigationCompleted -= WebView_NavigationCompleted;
		_webView.NavigationStarting -= WebView_NavigationStarting;
		if (_isWebViewReady)
		{
			_webView.CoreWebView2.NewWindowRequested -= CoreWebView2_NewWindowRequested;
		}

		ActualThemeChanged -= PostView_ActualThemeChanged;
		if (ViewModel is not null)
		{
			ViewModel.ReloadRequested -= ViewModel_ReloadRequested;
			ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
		}
	}

	private void PostView_ActualThemeChanged(FrameworkElement sender, object args)
	{
		if (_isWebViewReady)
		{
			ApplyColorScheme();
		}
	}

	private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
	{
		if (e.PropertyName == nameof(PostViewModel.EmbedUrl))
		{
			NavigateToPost();
		}
		else if (e.PropertyName == nameof(PostViewModel.IsCommentsOpen))
		{
			UpdateCommentsColumn();
		}
	}

	private async void ViewModel_ReloadRequested(object? sender, EventArgs e)
	{
		if (!_isWebViewReady)
		{
			await InitializeWebViewAsync();
		}
		else if (ViewModel?.EmbedUrl is { } url)
		{
			// Source already holds this URL, so assigning it again would not navigate.
			_webView.CoreWebView2.Navigate(url.AbsoluteUri);
		}
	}

	private void WebView_NavigationCompleted(Microsoft.UI.Xaml.Controls.WebView2 sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs args) =>
		ViewModel?.OnContentLoaded(args.IsSuccess, args.HttpStatusCode);

	private void WebView_NavigationStarting(Microsoft.UI.Xaml.Controls.WebView2 sender, Microsoft.Web.WebView2.Core.CoreWebView2NavigationStartingEventArgs args)
	{
		if (ViewModel is not null && Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri) && !ViewModel.HandleLink(uri))
		{
			args.Cancel = true;
		}
	}

	private void CoreWebView2_NewWindowRequested(Microsoft.Web.WebView2.Core.CoreWebView2 sender, Microsoft.Web.WebView2.Core.CoreWebView2NewWindowRequestedEventArgs args)
	{
		// A new window never hosts post links: they either open natively or leave the app.
		args.Handled = true;
		if (ViewModel is not null && Uri.TryCreate(args.Uri, UriKind.Absolute, out var uri))
		{
			ViewModel.HandleLink(uri);
		}
	}

	private void NavigateToPost()
	{
		if (_isWebViewReady && ViewModel?.EmbedUrl is { } url)
		{
			_webView.Source = url;
		}
	}

	// The embed follows prefers-color-scheme; keep it in step with the app rather than the OS.
	private void ApplyColorScheme()
	{
#if WINDOWS
		_webView.CoreWebView2.Profile.PreferredColorScheme = ActualTheme == ElementTheme.Dark ?
			Microsoft.Web.WebView2.Core.CoreWebView2PreferredColorScheme.Dark :
			Microsoft.Web.WebView2.Core.CoreWebView2PreferredColorScheme.Light;
#endif
	}
}

public partial class PostViewBase : PageBase<PostViewModel>
{
}
