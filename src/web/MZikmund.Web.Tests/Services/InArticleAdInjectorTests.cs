using Microsoft.Extensions.Options;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Services.Ads;
using MZikmund.Web.Services;

namespace MZikmund.Web.Tests.Services;

public class InArticleAdInjectorTests
{
	private static readonly string LongPost = string.Concat(
		Enumerable.Repeat($"<p>{string.Join(' ', Enumerable.Repeat("word", 100))}.</p>\n", 10));

	private static AdsOptions Options(Action<AdsOptions>? configure = null)
	{
		AdsOptions options = new()
		{
			Enabled = true,
			Client = "ca-pub-123",
			ArticleBottomSlot = "111",
			InArticle = { Enabled = true },
		};
		configure?.Invoke(options);
		return options;
	}

	private static string Inject(AdsOptions options, string? html = null) =>
		new InArticleAdInjector(Microsoft.Extensions.Options.Options.Create(options)).Inject(html ?? LongPost);

	[Fact]
	public void Defaults_MatchThePlacementRules()
	{
		InArticleAdsOptions options = new();
		InArticleAdRules rules = new();

		Assert.Equal(rules.MinWords, options.MinWords);
		Assert.Equal(rules.WordsPerAd, options.WordsPerAd);
		Assert.Equal(rules.MaxAds, options.MaxAds);
		Assert.Equal(rules.MinParagraphsBeforeFirstAd, options.MinParagraphsBeforeFirstAd);
		Assert.Equal(rules.MinWordsBeforeFirstAd, options.MinWordsBeforeFirstAd);
		Assert.Equal(rules.MinWordsBetweenAds, options.MinWordsBetweenAds);
		Assert.Equal(rules.MinWordsAfterLastAd, options.MinWordsAfterLastAd);
	}

	[Fact]
	public void UnconfiguredOptions_LeaveThePostAlone()
	{
		Assert.Equal(LongPost, Inject(new AdsOptions()));
	}

	[Fact]
	public void AdsOff_LeavesThePostAlone()
	{
		Assert.Equal(LongPost, Inject(Options(options => options.Enabled = false)));
	}

	[Fact]
	public void InArticleOff_LeavesThePostAlone()
	{
		Assert.Equal(LongPost, Inject(Options(options => options.InArticle.Enabled = false)));
	}

	[Theory]
	[InlineData("", "111")]
	[InlineData("ca-pub-123", "")]
	public void WithoutAClientOrAnyUnit_LeavesThePostAlone(string client, string bottomSlot)
	{
		var options = Options(options =>
		{
			options.Client = client;
			options.ArticleBottomSlot = bottomSlot;
		});

		Assert.Equal(LongPost, Inject(options));
	}

	[Fact]
	public void Slot_IsLabelledWithAnAllowedLabel()
	{
		var html = Inject(Options());

		Assert.Contains("<aside class=\"in-article-ad\" data-in-article-ad aria-label=\"Advertisements\">", html);
		Assert.Contains("<div class=\"in-article-ad__label\" aria-hidden=\"true\">Advertisements</div>", html);
	}

	[Fact]
	public void Slot_IsNotClaimableByTheAdScriptUntilRequested()
	{
		var html = Inject(Options());

		// AdSlots.ts adds the class when the slot nears the viewport.
		Assert.DoesNotContain("adsbygoogle", html);
		Assert.DoesNotContain("<script", html);
	}

	[Fact]
	public void WithAnInArticleUnit_RendersTheFluidLayout()
	{
		var html = Inject(Options(options => options.InArticle.Slot = "222"));

		Assert.Contains("data-ad-client=\"ca-pub-123\" data-ad-slot=\"222\" data-ad-layout=\"in-article\" data-ad-format=\"fluid\"", html);
	}

	[Fact]
	public void WithoutAnInArticleUnit_ReusesTheArticleDisplayUnit()
	{
		var html = Inject(Options());

		Assert.Contains("data-ad-client=\"ca-pub-123\" data-ad-slot=\"111\" data-ad-format=\"auto\"", html);
		Assert.DoesNotContain("data-ad-layout", html);
	}

	[Fact]
	public void ConfiguredValues_AreEncoded()
	{
		var html = Inject(Options(options => options.Client = "\"><script>"));

		Assert.DoesNotContain("<script", html);
	}

	[Fact]
	public void Thresholds_ComeFromConfiguration()
	{
		var options = Options(options => options.InArticle.MinWords = 5000);

		Assert.Equal(LongPost, Inject(options));
	}

	[Fact]
	public void OptOutMarker_IsHonoured()
	{
		var html = "<!-- no-ads -->\n" + LongPost;

		Assert.Equal(html, Inject(Options(), html));
	}
}
