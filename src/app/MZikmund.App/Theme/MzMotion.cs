using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Hosting;
using Windows.UI.ViewManagement;

namespace MZikmund.Theme;

/// <summary>
/// The site's entrance motion (mz-fade-up): an element fades in while rising into place, once,
/// when it first loads. It runs on the compositor, so it costs no layout.
/// </summary>
public static class MzMotion
{
	private const double RiseDistance = 16;
	private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(333);
	private static readonly TimeSpan StaggerStep = TimeSpan.FromMilliseconds(83);

	/// <summary>
	/// Identifies the Entrance attached property: the element's place in a staggered group, from 0.
	/// Negative, the default, turns the entrance off.
	/// </summary>
	public static readonly DependencyProperty EntranceProperty =
		DependencyProperty.RegisterAttached(
			"Entrance",
			typeof(int),
			typeof(MzMotion),
			new PropertyMetadata(-1, OnEntranceChanged));

	public static int GetEntrance(DependencyObject element) => (int)element.GetValue(EntranceProperty);

	public static void SetEntrance(DependencyObject element, int value) => element.SetValue(EntranceProperty, value);

	private static void OnEntranceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not FrameworkElement element)
		{
			return;
		}

		element.Loaded -= OnLoaded;
		if ((int)e.NewValue >= 0)
		{
			element.Loaded += OnLoaded;
		}
	}

	private static void OnLoaded(object sender, RoutedEventArgs e)
	{
		var element = (FrameworkElement)sender;

		// Once only: a cached page coming back into view is not an arrival.
		element.Loaded -= OnLoaded;

		// The system "animation effects" switch, the app's prefers-reduced-motion.
		if (!new UISettings().AnimationsEnabled)
		{
			return;
		}

		ElementCompositionPreview.SetIsTranslationEnabled(element, true);
		var visual = ElementCompositionPreview.GetElementVisual(element);
		var compositor = visual.Compositor;
		var delay = StaggerStep * GetEntrance(element);
		var decelerate = compositor.CreateCubicBezierEasingFunction(new Vector2(0, 0), new Vector2(0, 1));

		// Uno has no KeyFrameAnimation.DelayTime, so the wait is a held first keyframe instead.
		var total = delay + Duration;
		var start = (float)(delay / total);
		Vector3 below = new(0, (float)RiseDistance, 0);

		var fade = compositor.CreateScalarKeyFrameAnimation();
		fade.InsertKeyFrame(0, 0);
		fade.InsertKeyFrame(start, 0);
		fade.InsertKeyFrame(1, 1, decelerate);
		fade.Duration = total;
		visual.StartAnimation("Opacity", fade);

		var rise = compositor.CreateVector3KeyFrameAnimation();
		rise.InsertKeyFrame(0, below);
		rise.InsertKeyFrame(start, below);
		rise.InsertKeyFrame(1, Vector3.Zero, decelerate);
		rise.Duration = total;
		visual.StartAnimation("Translation", rise);
	}
}
