using Uno.UI.Hosting;

var host = UnoPlatformHostBuilder.Create()
	.App(() => new MZikmund.Demos.App())
	.UseWebAssembly()
	.Build();

await host.RunAsync();
