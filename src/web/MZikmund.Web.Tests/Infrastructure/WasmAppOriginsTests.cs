using MZikmund.Web.Infrastructure;

namespace MZikmund.Web.Tests.Infrastructure;

public class WasmAppOriginsTests
{
	private static readonly WasmAppOrigins Origins = new(
		["https://mzikmund.app", "http://localhost:5000"],
		"jolly-mushroom-02ffa100f.2.azurestaticapps.net");

	[Theory]
	[InlineData("https://mzikmund.app")]
	[InlineData("http://localhost:5000")]
	[InlineData("https://jolly-mushroom-02ffa100f.2.azurestaticapps.net")]
	[InlineData("https://jolly-mushroom-02ffa100f-683.eastus2.2.azurestaticapps.net")]
	[InlineData("https://jolly-mushroom-02ffa100f-feature-x.westeurope.2.azurestaticapps.net")]
	[InlineData("https://JOLLY-MUSHROOM-02FFA100F-683.EASTUS2.2.AZURESTATICAPPS.NET")]
	public void AllowsTheAppAndItsPreviews(string origin) => Assert.True(Origins.IsAllowed(origin));

	[Theory]
	[InlineData("https://evil.example.com")]
	[InlineData("http://jolly-mushroom-02ffa100f-683.eastus2.2.azurestaticapps.net")]
	[InlineData("https://other-app-1234abcd-683.eastus2.2.azurestaticapps.net")]
	[InlineData("https://jolly-mushroom-02ffa100fx-683.eastus2.2.azurestaticapps.net")]
	[InlineData("https://jolly-mushroom-02ffa100f-683.eastus2.2.azurestaticapps.net.evil.com")]
	[InlineData("https://evil.com/jolly-mushroom-02ffa100f-683.eastus2.2.azurestaticapps.net")]
	[InlineData("https://jolly-mushroom-02ffa100f-683.eastus2.2.azurestaticapps.net:8443")]
	[InlineData("https://a.b.jolly-mushroom-02ffa100f-683.eastus2.2.azurestaticapps.net")]
	[InlineData("null")]
	[InlineData("")]
	public void RejectsEverythingElse(string origin) => Assert.False(Origins.IsAllowed(origin));

	[Fact]
	public void WithoutPreviewHostOnlyExactOriginsAreAllowed()
	{
		WasmAppOrigins origins = new(["https://mzikmund.app"], previewHost: null);

		Assert.True(origins.IsAllowed("https://mzikmund.app"));
		Assert.False(origins.IsAllowed("https://jolly-mushroom-02ffa100f-683.eastus2.2.azurestaticapps.net"));
	}
}
