namespace MZikmund.Controls;

/// <summary>
/// A settings row in the shape of the Toolkit's SettingsCard, which has no Uno 7 build yet.
/// </summary>
public partial class MzSettingsCard : ContentControl
{
	// Same breakpoint as the Toolkit's SettingsCard: below it the content wraps under the text.
	private const double CompactWidth = 476;

	public static readonly DependencyProperty HeaderProperty =
		DependencyProperty.Register(nameof(Header), typeof(string), typeof(MzSettingsCard), new PropertyMetadata(""));

	public static readonly DependencyProperty DescriptionProperty =
		DependencyProperty.Register(nameof(Description), typeof(string), typeof(MzSettingsCard), new PropertyMetadata("", (d, _) => ((MzSettingsCard)d).UpdateDescription()));

	public static readonly DependencyProperty GlyphProperty =
		DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(MzSettingsCard), new PropertyMetadata(""));

	public MzSettingsCard()
	{
		DefaultStyleKey = typeof(MzSettingsCard);
		SizeChanged += (_, _) => UpdateLayoutState();
	}

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();
		UpdateLayoutState();
		UpdateDescription();
	}

	// An empty description would still hold a line and push the header off centre.
	private void UpdateDescription()
	{
		if (GetTemplateChild("DescriptionText") is TextBlock description)
		{
			description.Visibility = string.IsNullOrEmpty(Description) ? Visibility.Collapsed : Visibility.Visible;
		}
	}

	private void UpdateLayoutState()
	{
		var isCompact = Content is not null && ActualWidth > 0 && ActualWidth < CompactWidth;
		VisualStateManager.GoToState(this, isCompact ? "Compact" : "Wide", useTransitions: false);
	}

	public string Header
	{
		get => (string)GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public string Description
	{
		get => (string)GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	public string Glyph
	{
		get => (string)GetValue(GlyphProperty);
		set => SetValue(GlyphProperty, value);
	}
}
