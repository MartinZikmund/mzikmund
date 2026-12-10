namespace MZikmund.Web.Configuration;

/// <summary>
/// Google AdSense setup. Loaded from appsettings.json [Ads] section.
/// </summary>
public class AdsOptions
{
	/// <summary>Master switch: off means no ad script and no ad units anywhere.</summary>
	public bool Enabled { get; set; }

	/// <summary>AdSense publisher ID (ca-pub-...).</summary>
	public string Client { get; set; } = "";

	/// <summary>Responsive display unit shown below each article.</summary>
	public string ArticleBottomSlot { get; set; } = "";

	public InArticleAdsOptions InArticle { get; set; } = new();
}

/// <summary>
/// Ads woven into the article body. Word counts are prose words; defaults mirror InArticleAdRules.
/// </summary>
public class InArticleAdsOptions
{
	public bool Enabled { get; set; }

	/// <summary>
	/// In-article (fluid) unit ID. Empty falls back to <see cref="AdsOptions.ArticleBottomSlot"/> as a responsive display unit.
	/// </summary>
	public string Slot { get; set; } = "";

	/// <summary>Posts shorter than this get no automatic in-article ads.</summary>
	public int MinWords { get; set; } = 600;

	/// <summary>One ad per this many words (300 at the least).</summary>
	public int WordsPerAd { get; set; } = 800;

	/// <summary>Hard cap per post.</summary>
	public int MaxAds { get; set; } = 3;

	public int MinParagraphsBeforeFirstAd { get; set; } = 3;

	public int MinWordsBeforeFirstAd { get; set; } = 150;

	/// <summary>Spacing between two in-article ads (300 at the least).</summary>
	public int MinWordsBetweenAds { get; set; } = 500;

	/// <summary>Distance kept from the end-of-article ad.</summary>
	public int MinWordsAfterLastAd { get; set; } = 250;
}
