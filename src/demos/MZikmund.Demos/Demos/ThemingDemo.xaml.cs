using Microsoft.UI.Xaml.Controls.Primitives;

namespace MZikmund.Demos.Demos;

public sealed partial class ThemingDemo : UserControl
{
	public ThemingDemo()
	{
		InitializeComponent();
		Loaded += (_, _) => ApplyCornerRadius(RadiusSlider.Value);
	}

	private void OnThemeChanged(object sender, SelectionChangedEventArgs e) =>
		Sample.RequestedTheme = ThemeChoice.SelectedIndex switch
		{
			1 => ElementTheme.Light,
			2 => ElementTheme.Dark,
			_ => ElementTheme.Default,
		};

	private void OnRadiusChanged(object sender, RangeBaseValueChangedEventArgs e) => ApplyCornerRadius(e.NewValue);

	// ControlCornerRadius is read once when a template applies, so the live value goes straight onto each control.
	private void ApplyCornerRadius(double radius)
	{
		if (SampleCard is null)
		{
			return;
		}

		Sample.CornerRadius = new CornerRadius(radius * 2);
		SampleCard.CornerRadius = new CornerRadius(radius * 2);
		foreach (var control in Descendants(Sample).OfType<Control>())
		{
			if (control is not Slider and not ToggleSwitch and not CheckBox)
			{
				control.CornerRadius = new CornerRadius(radius);
			}
		}
	}

	private void OnSave(object sender, RoutedEventArgs e)
	{
		var name = string.IsNullOrWhiteSpace(NameBox.Text) ? "stranger" : NameBox.Text.Trim();
		SavedBar.Message = $"Nice to meet you, {name}.";
		SavedBar.IsOpen = true;
	}

	private void OnCancel(object sender, RoutedEventArgs e)
	{
		NameBox.Text = "";
		SavedBar.IsOpen = false;
	}

	private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
	{
		var count = VisualTreeHelper.GetChildrenCount(parent);
		for (var i = 0; i < count; i++)
		{
			var child = VisualTreeHelper.GetChild(parent, i);
			yield return child;
			if (child is not Control)
			{
				foreach (var descendant in Descendants(child))
				{
					yield return descendant;
				}
			}
		}
	}
}
