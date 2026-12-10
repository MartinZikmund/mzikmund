namespace MZikmund.Web.Core.Services.Ads;

/// <summary>
/// Thresholds for in-article ad placement. All word counts are prose words: code, scripts and markup don't count.
/// </summary>
public sealed record InArticleAdRules
{
	/// <summary>
	/// Shortest spacing the rules can be configured to. An ad is about as tall as 100 words on a phone,
	/// so 300 words of text per ad keeps mobile ad density at or below 25 %.
	/// </summary>
	public const int SpacingFloor = 300;

	/// <summary>Posts shorter than this get no automatic ads.</summary>
	public int MinWords { get; init; } = 600;

	/// <summary>One automatic ad per this many words.</summary>
	public int WordsPerAd { get; init; } = 800;

	/// <summary>Hard cap per post, manual markers included.</summary>
	public int MaxAds { get; init; } = 3;

	public int MinParagraphsBeforeFirstAd { get; init; } = 3;

	public int MinWordsBeforeFirstAd { get; init; } = 150;

	public int MinWordsBetweenAds { get; init; } = 500;

	/// <summary>Keeps the last in-article ad away from the end-of-article ad.</summary>
	public int MinWordsAfterLastAd { get; init; } = 250;

	/// <summary>Clamps values that would break the density guarantee or make no sense.</summary>
	public InArticleAdRules Normalize() => this with
	{
		MinWords = Math.Max(0, MinWords),
		WordsPerAd = Math.Max(SpacingFloor, WordsPerAd),
		MaxAds = Math.Max(0, MaxAds),
		MinParagraphsBeforeFirstAd = Math.Max(2, MinParagraphsBeforeFirstAd),
		MinWordsBeforeFirstAd = Math.Max(0, MinWordsBeforeFirstAd),
		MinWordsBetweenAds = Math.Max(SpacingFloor, MinWordsBetweenAds),
		MinWordsAfterLastAd = Math.Max(0, MinWordsAfterLastAd),
	};
}
