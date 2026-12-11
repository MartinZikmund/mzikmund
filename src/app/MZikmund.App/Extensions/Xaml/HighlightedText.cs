using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Documents;
using MZikmund.DataContracts.Search;

namespace MZikmund.Extensions.Xaml;

/// <summary>
/// Fills a <see cref="TextBlock"/> with search text segments, drawing the matched ones bold.
/// </summary>
public static class HighlightedText
{
	public static readonly DependencyProperty SegmentsProperty = DependencyProperty.RegisterAttached(
		"Segments", typeof(IReadOnlyList<SearchTextSegment>), typeof(HighlightedText), new PropertyMetadata(null, OnSegmentsChanged));

	public static IReadOnlyList<SearchTextSegment>? GetSegments(DependencyObject element) =>
		(IReadOnlyList<SearchTextSegment>?)element.GetValue(SegmentsProperty);

	public static void SetSegments(DependencyObject element, IReadOnlyList<SearchTextSegment>? value) =>
		element.SetValue(SegmentsProperty, value);

	private static void OnSegmentsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not TextBlock textBlock)
		{
			return;
		}

		textBlock.Inlines.Clear();
		if (e.NewValue is not IReadOnlyList<SearchTextSegment> segments)
		{
			return;
		}

		foreach (var segment in segments)
		{
			Run run = new() { Text = segment.Text };
			if (segment.IsMatch)
			{
				// Inter ships one file per weight off Windows, so the weight alone would not show.
				if (Application.Current.Resources.TryGetValue("MzFontFamilySemiBold", out var family) && family is FontFamily semiBold)
				{
					run.FontFamily = semiBold;
				}

				run.FontWeight = FontWeights.SemiBold;
			}

			textBlock.Inlines.Add(run);
		}
	}
}
