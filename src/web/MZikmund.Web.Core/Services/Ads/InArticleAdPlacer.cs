using System.Text;
using System.Text.RegularExpressions;

namespace MZikmund.Web.Core.Services.Ads;

public sealed record InArticleAdPlacement(string Html, int Count);

/// <summary>
/// Weaves ad slots into rendered post HTML. A slot only ever goes between two top-level blocks,
/// after a full paragraph and before a heading or another paragraph - never next to code, embeds,
/// images, lists, tables or quotes, where it could be mistaken for content or clicked by accident.
/// </summary>
public static partial class InArticleAdPlacer
{
	// A one-liner before the slot is no buffer against whatever sits above it (code, an embed, an image).
	private const int MinWordsInParagraphBefore = 20;

	// Shorter "paragraphs" after the slot are captions or lone links.
	private const int MinWordsInParagraphAfter = 8;

	public static InArticleAdPlacement Place(string? html, string slotHtml, InArticleAdRules rules)
	{
		if (string.IsNullOrWhiteSpace(html))
		{
			return new(html ?? "", 0);
		}

		rules = rules.Normalize();
		if (rules.MaxAds == 0 || OptOutRegex().IsMatch(html) || !HtmlBlockScanner.TryScan(html, out var blocks))
		{
			return new(html, 0);
		}

		var gaps = FindGaps(html, blocks, out var totalWords);
		List<Gap> placed = new();

		var manual = gaps.Where(gap => gap.IsManual).ToList();
		foreach (var gap in manual)
		{
			if (placed.Count < rules.MaxAds && IsAllowed(gap, placed, totalWords, rules))
			{
				placed.Add(gap);
			}
		}

		// Markers mean the author picked the spots; the algorithm stays out of it.
		if (manual.Count == 0 && totalWords >= rules.MinWords)
		{
			var count = Math.Min(rules.MaxAds, Math.Max(1, totalWords / rules.WordsPerAd));
			for (var index = 1; index <= count; index++)
			{
				var target = totalWords * index / (count + 1);
				var best = gaps
					.Where(gap => IsAllowed(gap, placed, totalWords, rules))
					.MinBy(gap => Math.Abs(gap.WordsBefore - target) + BoundaryPenalty(gap, rules));
				if (best is not null)
				{
					placed.Add(best);
				}
			}
		}

		if (placed.Count == 0)
		{
			return new(html, 0);
		}

		StringBuilder builder = new(html.Length + placed.Count * (slotHtml.Length + 2));
		var position = 0;
		foreach (var gap in placed.OrderBy(gap => gap.Start))
		{
			builder.Append(html, position, gap.Start - position).Append(slotHtml).Append('\n');
			position = gap.End;
		}

		builder.Append(html, position, html.Length - position);
		return new(builder.ToString(), placed.Count);
	}

	private static List<Gap> FindGaps(string html, List<HtmlBlock> blocks, out int totalWords)
	{
		List<Gap> gaps = new();
		HtmlBlock? previous = null;
		var words = 0;
		var paragraphs = 0;
		for (var index = 0; index < blocks.Count; index++)
		{
			var block = blocks[index];
			if (block.Kind == HtmlBlockKind.Comment)
			{
				if (AdMarkerRegex().IsMatch(html.AsSpan(block.Start, block.End - block.Start)))
				{
					var next = blocks.Skip(index + 1).FirstOrDefault(candidate => candidate.Kind != HtmlBlockKind.Comment);
					gaps.Add(new(block.Start, block.End, words, paragraphs, previous, next, IsManual: true));
				}

				continue;
			}

			gaps.Add(new(block.Start, block.Start, words, paragraphs, previous, block, IsManual: false));
			words += block.Words;
			if (block.Tag == "p" && block.Words > 0)
			{
				paragraphs++;
			}

			previous = block;
		}

		totalWords = words;
		return gaps;
	}

	private static bool IsAllowed(Gap gap, List<Gap> placed, int totalWords, InArticleAdRules rules) =>
		IsParagraph(gap.Previous, MinWordsInParagraphBefore) && !gap.Previous!.EndsWithColon &&
		(IsParagraph(gap.Next, MinWordsInParagraphAfter) || IsHeading(gap.Next)) &&
		gap.ParagraphsBefore >= rules.MinParagraphsBeforeFirstAd &&
		gap.WordsBefore >= rules.MinWordsBeforeFirstAd &&
		totalWords - gap.WordsBefore >= rules.MinWordsAfterLastAd &&
		placed.TrueForAll(other => Math.Abs(other.WordsBefore - gap.WordsBefore) >= rules.MinWordsBetweenAds);

	private static bool IsParagraph(HtmlBlock? block, int minWords) =>
		block is { Kind: HtmlBlockKind.Element, Tag: "p", HasMedia: false } && block.Words >= minWords;

	private static bool IsHeading(HtmlBlock? block) =>
		block is { Kind: HtmlBlockKind.Element, Tag: "h2" or "h3" or "h4", HasMedia: false };

	// A section boundary is the natural pause; mid-section is the fallback.
	private static int BoundaryPenalty(Gap gap, InArticleAdRules rules) => gap.Next?.Tag switch
	{
		"h2" => 0,
		"h3" or "h4" => rules.WordsPerAd / 8,
		_ => rules.WordsPerAd / 4,
	};

	private sealed record Gap(int Start, int End, int WordsBefore, int ParagraphsBefore, HtmlBlock? Previous, HtmlBlock? Next, bool IsManual);

	[GeneratedRegex(@"<!--\s*no-ads\s*-->", RegexOptions.IgnoreCase)]
	private static partial Regex OptOutRegex();

	[GeneratedRegex(@"^<!--\s*ad\s*-->$", RegexOptions.IgnoreCase)]
	private static partial Regex AdMarkerRegex();
}
