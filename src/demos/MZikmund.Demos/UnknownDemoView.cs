namespace MZikmund.Demos;

/// <summary>
/// Shown for a missing or misspelled <c>?demo=</c>; lists what exists instead.
/// </summary>
public sealed partial class UnknownDemoView : ScrollViewer
{
	public UnknownDemoView(string? requested, DemoShell shell)
	{
		StackPanel content = new()
		{
			Spacing = 12,
			MaxWidth = 560,
			Padding = new Thickness(24),
			VerticalAlignment = VerticalAlignment.Center,
		};

		content.Children.Add(new TextBlock
		{
			Text = string.IsNullOrEmpty(requested) ? "Pick a demo" : $"There's no demo called \"{requested}\"",
			Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
			TextWrapping = TextWrapping.Wrap,
		});
		content.Children.Add(new TextBlock
		{
			Text = "These are the interactive Uno Platform demos from mzikmund.dev:",
			TextWrapping = TextWrapping.Wrap,
		});

		foreach (var demo in DemoShell.Available)
		{
			Button button = new()
			{
				HorizontalAlignment = HorizontalAlignment.Stretch,
				HorizontalContentAlignment = HorizontalAlignment.Left,
				Padding = new Thickness(16, 12, 16, 12),
				Content = new StackPanel
				{
					Spacing = 2,
					Children =
					{
						new TextBlock { Text = demo.Title, Style = (Style)Application.Current.Resources["BodyStrongTextBlockStyle"] },
						new TextBlock { Text = demo.Description, TextWrapping = TextWrapping.Wrap, Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"] },
					},
				},
			};
			button.Click += (_, _) => shell.Show(demo.Name);
			content.Children.Add(button);
		}

		Content = content;
	}
}
