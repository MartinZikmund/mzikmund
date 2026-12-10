using System.Runtime.InteropServices.JavaScript;
using MZikmund.Demos.Demos;
using MZikmund.Shared.Demos;

namespace MZikmund.Demos;

/// <summary>
/// Root of the window: hosts one demo picked by name and applies the theme the embedding page asked for.
/// </summary>
public sealed partial class DemoShell : UserControl
{
	private static readonly Dictionary<string, Func<UIElement>> Registry = new(StringComparer.OrdinalIgnoreCase)
	{
		["theming"] = () => new ThemingDemo(),
		["easing"] = () => new EasingDemo(),
		["layout"] = () => new LayoutDemo(),
	};

	public DemoShell(HostQuery query)
	{
		InitializeComponent();
		RequestedTheme = query.Theme;
		Show(query.Demo);

		if (JSHost.GlobalThis.HasProperty("mzDemos"))
		{
			HostInterop.ListenForTheme(theme =>
				DispatcherQueue.TryEnqueue(() => RequestedTheme = HostQuery.ParseTheme(theme)));
		}
	}

	internal static IEnumerable<DemoInfo> Available =>
		DemoCatalog.All.Where(demo => Registry.ContainsKey(demo.Name));

	public void Show(string? name)
	{
		Root.Children.Clear();
		Root.Children.Add(name is not null && Registry.TryGetValue(name, out var create)
			? create()
			: new UnknownDemoView(name, this));
	}
}
