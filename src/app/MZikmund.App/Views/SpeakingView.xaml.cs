using MZikmund.ViewModels;
using MZikmund.ViewModels.Items;

namespace MZikmund.Views;

public sealed partial class SpeakingView : SpeakingViewBase
{
	private static Style? _pillStyle;
	private static Style? _selectedPillStyle;

	public SpeakingView()
	{
		this.InitializeComponent();
		_pillStyle ??= (Style)Application.Current.Resources["MzTagPillButtonStyle"];
		_selectedPillStyle ??= (Style)Resources["SelectedTopicPillStyle"];
	}

	public static Style? PillStyle(bool isSelected) => isSelected ? _selectedPillStyle : _pillStyle;

	private void TopicPill_Click(object sender, RoutedEventArgs e)
	{
		if (sender is FrameworkElement { DataContext: TalkTopicFilterViewModel topic })
		{
			ViewModel?.SelectTopic(topic);
		}
	}

	private async void Link_Click(object sender, RoutedEventArgs e)
	{
		if (ViewModel is not null && sender is FrameworkElement { Tag: Uri uri })
		{
			await ViewModel.OpenLinkCommand.ExecuteAsync(uri);
		}
	}
}

public partial class SpeakingViewBase : PageBase<SpeakingViewModel>
{
}
