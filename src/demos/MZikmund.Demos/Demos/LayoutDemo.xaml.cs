using System.Text;

namespace MZikmund.Demos.Demos;

public sealed partial class LayoutDemo : UserControl
{
	private bool _ready;

	public LayoutDemo()
	{
		InitializeComponent();
		_ready = true;
		Rebuild();
	}

	private bool IsGrid => PanelChoice.SelectedIndex == 1;

	private void OnChanged(object sender, object e)
	{
		if (_ready)
		{
			Rebuild();
		}
	}

	private void Rebuild()
	{
		var count = (int)ItemsSlider.Value;
		var columns = (int)ColumnsSlider.Value;
		var spacing = SpacingSlider.Value;
		var alignment = AlignmentChoice.SelectedItem is string name ? Enum.Parse<HorizontalAlignment>(name) : HorizontalAlignment.Stretch;
		var orientation = OrientationChoice.SelectedIndex == 1 ? Orientation.Horizontal : Orientation.Vertical;

		OrientationChoice.Visibility = IsGrid ? Visibility.Collapsed : Visibility.Visible;
		ColumnsSlider.Visibility = IsGrid ? Visibility.Visible : Visibility.Collapsed;

		Panel panel;
		if (IsGrid)
		{
			Grid grid = new() { ColumnSpacing = spacing, RowSpacing = spacing };
			for (var c = 0; c < columns; c++)
			{
				grid.ColumnDefinitions.Add(new ColumnDefinition());
			}

			for (var r = 0; r < (count + columns - 1) / columns; r++)
			{
				grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			}

			panel = grid;
		}
		else
		{
			panel = new StackPanel { Orientation = orientation, Spacing = spacing };
		}

		for (var i = 0; i < count; i++)
		{
			var item = CreateItem(i, alignment);
			if (IsGrid)
			{
				Grid.SetColumn(item, i % columns);
				Grid.SetRow(item, i / columns);
			}

			panel.Children.Add(item);
		}

		PanelHost.Content = panel;
		XamlText.Text = DescribeXaml(count, columns, spacing, alignment, orientation);
	}

	// Styles rather than brushes, so ThemeResource keeps following the theme.
	private static Border CreateItem(int index, HorizontalAlignment alignment) => new()
	{
		Style = (Style)Application.Current.Resources["LayoutItemStyle"],
		HorizontalAlignment = alignment,
		// Fading the accent tells the items apart without a second hue.
		Opacity = 1 - (index % 3 * 0.2),
		Child = new TextBlock
		{
			Style = (Style)Application.Current.Resources["LayoutItemTextStyle"],
			Text = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
		},
	};

	private string DescribeXaml(int count, int columns, double spacing, HorizontalAlignment alignment, Orientation orientation)
	{
		StringBuilder xaml = new();
		var itemAlignment = alignment == HorizontalAlignment.Stretch ? "" : $" HorizontalAlignment=\"{alignment}\"";
		if (IsGrid)
		{
			xaml.Append($"<Grid ColumnSpacing=\"{spacing}\" RowSpacing=\"{spacing}\">\n");
			xaml.Append($"    <!-- {columns} × * columns, Auto rows -->\n");
			for (var i = 0; i < count; i++)
			{
				xaml.Append($"    <Border Grid.Row=\"{i / columns}\" Grid.Column=\"{i % columns}\"{itemAlignment} />\n");
			}

			xaml.Append("</Grid>");
		}
		else
		{
			xaml.Append($"<StackPanel Orientation=\"{orientation}\" Spacing=\"{spacing}\">\n");
			xaml.Append($"    <Border{itemAlignment} /> × {count}\n");
			xaml.Append("</StackPanel>");
		}

		return xaml.ToString();
	}
}
