using Microsoft.UI.Xaml.Media;
using MZikmund.ViewModels.Items;
using Windows.Foundation;

namespace MZikmund.Controls;

/// <summary>
/// The post and video card. It reads an <see cref="ICardItem"/> from its DataContext and picks its
/// layout from its own width, the way the site's card does with container queries: media on top
/// when narrow, edge-to-edge media beside the text from <see cref="RowMinWidth"/> up.
/// </summary>
public partial class MzContentCard : Button
{
	private const double RowMinWidth = 480;
	private const double WideTitleMinWidth = 704;
	private const double LeadMinWidth = 768;
	private const double LeadMediaShare = 0.58;

	// YouTube thumbnails are 4:3 with the 16:9 frame letterboxed inside. Drawing them a third
	// taller than the media pane pushes the bars out of it.
	private const double LetterboxScale = 4d / 3d;

	public static readonly DependencyProperty IsLeadProperty =
		DependencyProperty.Register(nameof(IsLead), typeof(bool), typeof(MzContentCard), new PropertyMetadata(false, (d, _) => ((MzContentCard)d).UpdateLayoutState()));

	private FrameworkElement? _mediaHost;
	private FrameworkElement? _cardImage;

	public MzContentCard()
	{
		DefaultStyleKey = typeof(MzContentCard);
		SizeChanged += (_, _) => UpdateLayoutState();
		DataContextChanged += (_, _) => UpdateLayoutState();
	}

	/// <summary>
	/// Gets or sets a value indicating whether this is the lead card of its section, which gets a
	/// 16:9 media pane and larger type once it is wide enough.
	/// </summary>
	public bool IsLead
	{
		get => (bool)GetValue(IsLeadProperty);
		set => SetValue(IsLeadProperty, value);
	}

	protected override void OnApplyTemplate()
	{
		base.OnApplyTemplate();

		_mediaHost = GetTemplateChild("MediaHost") as FrameworkElement;
		_cardImage = GetTemplateChild("CardImage") as FrameworkElement;
		if (_mediaHost is { } mediaHost)
		{
			mediaHost.SizeChanged += (_, e) =>
			{
				mediaHost.Clip = new RectangleGeometry { Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };
				UpdateImageBox();
			};
		}

		UpdateLayoutState();
	}

	private void UpdateLayoutState()
	{
		var width = ActualWidth;
		if (width <= 0 || _mediaHost is null)
		{
			return;
		}

		var item = DataContext as ICardItem;
		var isStacked = width < RowMinWidth;
		var isLead = IsLead && width >= LeadMinWidth;

		if (isStacked)
		{
			// A narrow card without a picture drops the media pane instead of showing a placeholder.
			_mediaHost.Visibility = item is { HasCardImage: false } ? Visibility.Collapsed : Visibility.Visible;
			_mediaHost.Height = Math.Round(width / 2);
			_mediaHost.MinHeight = 0;
		}
		else
		{
			_mediaHost.Visibility = Visibility.Visible;
			_mediaHost.ClearValue(HeightProperty);
			_mediaHost.MinHeight = isLead ? Math.Round(width * LeadMediaShare * 9 / 16) : 0;
		}

		UpdateImageBox();

		var state = isStacked ? "Stacked" : isLead ? "Lead" : width >= WideTitleMinWidth ? "RowWide" : "Row";
		VisualStateManager.GoToState(this, state, useTransitions: false);
	}

	private void UpdateImageBox()
	{
		if (_cardImage is null || _mediaHost is null)
		{
			return;
		}

		var height = _mediaHost.ActualHeight;
		if (DataContext is ICardItem { IsVideo: true } && height > 0)
		{
			var overflow = height * (LetterboxScale - 1) / 2;
			_cardImage.Height = height * LetterboxScale;
			_cardImage.Margin = new Thickness(0, -overflow, 0, -overflow);
		}
		else
		{
			_cardImage.ClearValue(HeightProperty);
			_cardImage.Margin = new Thickness(0);
		}
	}
}
