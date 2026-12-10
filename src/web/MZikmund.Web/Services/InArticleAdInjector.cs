using System.Text.Encodings.Web;
using Microsoft.Extensions.Options;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Services.Ads;

namespace MZikmund.Web.Services;

public interface IInArticleAdInjector
{
	/// <summary>Adds ad slots to rendered post HTML, or returns it untouched when ads are off or don't fit.</summary>
	string Inject(string html);
}

public sealed class InArticleAdInjector : IInArticleAdInjector
{
	// AdSense allows exactly two labels: "Advertisements" and "Sponsored Links".
	public const string Label = "Advertisements";

	private readonly InArticleAdRules _rules;
	private readonly string? _slotHtml;

	public InArticleAdInjector(IOptions<AdsOptions> options)
	{
		var ads = options.Value;
		var inArticle = ads.InArticle;
		_rules = new()
		{
			MinWords = inArticle.MinWords,
			WordsPerAd = inArticle.WordsPerAd,
			MaxAds = inArticle.MaxAds,
			MinParagraphsBeforeFirstAd = inArticle.MinParagraphsBeforeFirstAd,
			MinWordsBeforeFirstAd = inArticle.MinWordsBeforeFirstAd,
			MinWordsBetweenAds = inArticle.MinWordsBetweenAds,
			MinWordsAfterLastAd = inArticle.MinWordsAfterLastAd,
		};

		if (ads.Enabled && inArticle.Enabled && !string.IsNullOrWhiteSpace(ads.Client))
		{
			_slotHtml = BuildSlot(ads);
		}
	}

	public string Inject(string html) =>
		_slotHtml is null ? html : InArticleAdPlacer.Place(html, _slotHtml, _rules).Html;

	// The <ins> gets its "adsbygoogle" class from AdSlots.ts just before it is requested: the ad
	// script fills the first unclaimed ins.adsbygoogle it finds, which must not be a far-away slot.
	private static string? BuildSlot(AdsOptions ads)
	{
		var encoder = HtmlEncoder.Default;
		string unit;
		if (!string.IsNullOrWhiteSpace(ads.InArticle.Slot))
		{
			unit = $"data-ad-slot=\"{encoder.Encode(ads.InArticle.Slot)}\" data-ad-layout=\"in-article\" data-ad-format=\"fluid\"";
		}
		else if (!string.IsNullOrWhiteSpace(ads.ArticleBottomSlot))
		{
			unit = $"data-ad-slot=\"{encoder.Encode(ads.ArticleBottomSlot)}\" data-ad-format=\"auto\" data-full-width-responsive=\"false\"";
		}
		else
		{
			return null;
		}

		return
			$"<aside class=\"in-article-ad\" data-in-article-ad aria-label=\"{Label}\">" +
			$"<div class=\"in-article-ad__label\" aria-hidden=\"true\">{Label}</div>" +
			$"<ins style=\"display:block;text-align:center\" data-ad-client=\"{encoder.Encode(ads.Client)}\" {unit}></ins>" +
			"</aside>";
	}
}
