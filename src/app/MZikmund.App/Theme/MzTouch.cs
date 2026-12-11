namespace MZikmund.Theme;

/// <summary>
/// Grows the button styles to touch size on phones, as the site does under <c>pointer: coarse</c>:
/// 44px for a regular control, 36px for a small one.
/// </summary>
public static class MzTouch
{
	private const double TouchTarget = 44;
	private const double SmallTouchTarget = 36;

	/// <summary>
	/// Applies the touch sizes. Call it before the first window is built: a style cannot change
	/// once a control has used it.
	/// </summary>
	public static void Apply(ResourceDictionary resources)
	{
		if (!OperatingSystem.IsAndroid() && !OperatingSystem.IsIOS())
		{
			return;
		}

		foreach (var name in new[] { "Standard", "Accent", "Subtle", "AccentSubtle" })
		{
			Grow(resources, $"Mz{name}ButtonStyle", TouchTarget);
			Grow(resources, $"Mz{name}ButtonSmallStyle", SmallTouchTarget);
		}
	}

	private static void Grow(ResourceDictionary resources, string key, double size)
	{
		if (resources.TryGetValue(key, out var value) && value is Style { IsSealed: false } style)
		{
			style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, size));
			style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, size));
		}
	}
}
