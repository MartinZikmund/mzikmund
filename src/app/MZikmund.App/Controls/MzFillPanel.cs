using Windows.Foundation;

namespace MZikmund.Controls;

/// <summary>
/// Lays its children out over whatever size it is given and asks for none itself, so a picture
/// inside it can never stretch its parent. The parent decides the size, as with CSS object-fit.
/// </summary>
public partial class MzFillPanel : Panel
{
	protected override Size MeasureOverride(Size availableSize)
	{
		foreach (var child in Children)
		{
			child.Measure(availableSize);
		}

		return new Size(0, 0);
	}

	protected override Size ArrangeOverride(Size finalSize)
	{
		Rect bounds = new(0, 0, finalSize.Width, finalSize.Height);
		foreach (var child in Children)
		{
			child.Arrange(bounds);
		}

		return finalSize;
	}
}
