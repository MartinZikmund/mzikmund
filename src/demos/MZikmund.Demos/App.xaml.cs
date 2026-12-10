namespace MZikmund.Demos;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override void OnLaunched(LaunchActivatedEventArgs args)
	{
		Window window = new();
		window.Content = new DemoShell(HostQuery.Read());
		window.Activate();
	}
}
