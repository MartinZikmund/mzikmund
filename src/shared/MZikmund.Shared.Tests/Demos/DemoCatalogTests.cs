using System.Text.Json;
using MZikmund.Shared.Demos;

namespace MZikmund.Shared.Tests.Demos;

public class DemoCatalogTests
{
	[Fact]
	public void ParsesEveryField()
	{
		var catalog = DemoCatalog.Parse("""
			[
				{
					"name": "easing",
					"title": "Easing function playground",
					"description": "Pick an easing function.",
					"height": 370,
					"sourceUrl": "https://example.com/demos/tree/abc/Demos/Easing",
					"downloadSizeMb": 12.3
				}
			]
			""");

		var demo = Assert.Single(catalog.All);
		Assert.Equal(new DemoInfo("easing", "Easing function playground", "Pick an easing function.", 370, "https://example.com/demos/tree/abc/Demos/Easing", 12.3), demo);
	}

	[Fact]
	public void OptionalFieldsHaveDefaults()
	{
		var catalog = DemoCatalog.Parse("""[{ "name": "layout", "title": "Layout" }]""");

		var demo = catalog.Find("layout")!;
		Assert.Equal("", demo.Description);
		Assert.Equal(DemoShortcode.DefaultHeight, demo.Height);
		Assert.Null(demo.SourceUrl);
		Assert.Null(demo.DownloadSizeMb);
	}

	[Fact]
	public void FindIgnoresCase()
	{
		var catalog = DemoCatalog.Parse("""[{ "name": "theming", "title": "Theming" }]""");

		Assert.NotNull(catalog.Find("Theming"));
		Assert.Null(catalog.Find("nope"));
	}

	[Fact]
	public void EntriesWithoutNameOrTitleAreSkipped()
	{
		var catalog = DemoCatalog.Parse("""
			[
				{ "title": "No name" },
				{ "name": "no-title" },
				{ "name": " ", "title": "Blank name" },
				{ "name": "ok", "title": "Fine", "somethingNew": true }
			]
			""");

		Assert.Equal("ok", Assert.Single(catalog.All).Name);
	}

	[Fact]
	public void FirstEntryWinsForDuplicateNames()
	{
		var catalog = DemoCatalog.Parse("""[{ "name": "a", "title": "First" }, { "name": "A", "title": "Second" }]""");

		Assert.Equal("First", catalog.Find("a")!.Title);
	}

	[Fact]
	public void AppsAreLookedUpSeparately()
	{
		var catalog = DemoCatalog.Parse("""
			[
				{ "name": "theming", "title": "Theming" },
				{ "name": "hello-uno", "kind": "app", "title": "Hello, Uno", "height": 320 },
				{ "name": "theming", "kind": "app", "title": "Theming app" }
			]
			""");

		Assert.Equal(DemoKind.App, catalog.FindApp("Hello-Uno")!.Kind);
		Assert.Null(catalog.Find("hello-uno"));
		Assert.Equal("Theming", catalog.Find("theming")!.Title);
		Assert.Equal("Theming app", catalog.FindApp("theming")!.Title);
		Assert.Equal(3, catalog.All.Count);
	}

	[Theory]
	[InlineData("host")]
	[InlineData("HOST")]
	[InlineData(null)]
	public void HostIsTheDefaultKind(string? kind)
	{
		var kindJson = kind is null ? "" : $", \"kind\": \"{kind}\"";
		var catalog = DemoCatalog.Parse($$"""[{ "name": "a", "title": "A"{{kindJson}} }]""");

		Assert.Equal(DemoKind.Host, catalog.Find("a")!.Kind);
	}

	[Fact]
	public void UnknownKindsAreSkipped()
	{
		var catalog = DemoCatalog.Parse("""[{ "name": "a", "title": "A", "kind": "plugin" }, { "name": "b", "title": "B" }]""");

		Assert.Equal("b", Assert.Single(catalog.All).Name);
		Assert.Null(catalog.FindApp("a"));
	}

	[Theory]
	[InlineData("")]
	[InlineData("null")]
	[InlineData("{ \"name\": \"theming\" }")]
	[InlineData("<html>Not found</html>")]
	[InlineData("[{ \"name\": \"x\", \"title\": \"y\", \"height\": \"tall\" }]")]
	public void MalformedManifestThrows(string json) =>
		Assert.ThrowsAny<JsonException>(() => DemoCatalog.Parse(json));
}
