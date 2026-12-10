namespace MZikmund.Shared.Demos;

/// <summary>
/// A demo the shared Uno Platform WebAssembly host can show, selected by <c>?demo=Name</c>.
/// </summary>
public sealed record DemoInfo(string Name, string Title, string Description, int Height);

/// <summary>
/// The demos in src/demos/MZikmund.Demos. That project links this file, so the host and the blog shortcode
/// can never disagree on which names exist.
/// </summary>
public static class DemoCatalog
{
	public static IReadOnlyList<DemoInfo> All { get; } =
	[
		new("theming", "Fluent controls and theming", "Real WinUI controls rendered by Uno Platform. Flip the theme and round the corners live.", 480),
		new("easing", "Easing function playground", "Pick an easing function, tweak its duration and watch a Storyboard animate it.", 460),
		new("layout", "Layout playground", "Tweak StackPanel and Grid properties and see both the layout and the XAML update.", 520),
	];

	public static DemoInfo? Find(string name) =>
		All.FirstOrDefault(demo => string.Equals(demo.Name, name, StringComparison.OrdinalIgnoreCase));
}
