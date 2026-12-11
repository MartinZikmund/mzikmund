using MZikmund.ViewModels;
using MZikmund.ViewModels.Items;

namespace MZikmund.Views;

public sealed partial class SearchView : SearchViewBase
{
	public SearchView()
	{
		this.InitializeComponent();
		Loaded += (_, _) => SearchBox.Focus(FocusState.Programmatic);
	}

	// Posts open in the app; anything else leaves for the website.
	public static string TrailingGlyph(bool isPost) =>
		(string)Application.Current.Resources[isPost ? "MzGlyphChevronRight" : "MzGlyphOpen"];

	public static string TopicGlyph(bool isTag) =>
		(string)Application.Current.Resources[isTag ? "MzGlyphTag" : "MzGlyphFolder"];

	private async void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
	{
		if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput && ViewModel is not null)
		{
			await ViewModel.SearchAfterTypingPauseAsync();
		}
	}

	private async void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
	{
		if (ViewModel is not null)
		{
			await ViewModel.SearchCommand.ExecuteAsync(null);
		}
	}

	private async void ResultRow_Click(object sender, RoutedEventArgs e)
	{
		if (ViewModel is not null && sender is FrameworkElement { DataContext: SearchResultItemViewModel item })
		{
			await ViewModel.OpenResultAsync(item);
		}
	}

	private async void TopicPill_Click(object sender, RoutedEventArgs e)
	{
		if (ViewModel is not null && sender is FrameworkElement { DataContext: SearchTopicItemViewModel topic })
		{
			await ViewModel.OpenTopicAsync(topic);
		}
	}
}

public partial class SearchViewBase : PageBase<SearchViewModel>
{
}
