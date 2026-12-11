using Microsoft.UI.Xaml.Media;

namespace MZikmund.ViewModels.Items;

/// <summary>
/// Data for <c>MzContentCard</c> (Theme/Styles/Cards.xaml), supplied through DataContext.
/// </summary>
public interface ICardItem
{
	ImageSource? CardImage { get; }

	bool HasCardImage { get; }

	string CardTitle { get; }

	string CardSummary { get; }

	/// <summary>
	/// Gets the date shown first in the card footer.
	/// </summary>
	string CardMeta { get; }

	/// <summary>
	/// Gets the second footer item: the reading time of a post, the source of a video.
	/// </summary>
	string CardSecondaryMeta { get; }

	bool HasCardSecondaryMeta { get; }

	/// <summary>
	/// Gets the one category chip a card has room for.
	/// </summary>
	string CardBadge { get; }

	bool HasCardBadge { get; }

	/// <summary>
	/// Gets the count of the categories the chip leaves out, as "+2".
	/// </summary>
	string CardMoreBadges { get; }

	bool HasCardMoreBadges { get; }

	bool IsVideo { get; }
}
