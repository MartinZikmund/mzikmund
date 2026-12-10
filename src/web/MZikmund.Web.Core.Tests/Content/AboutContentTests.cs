using System.Text.Json.Nodes;
using MZikmund.Web.Core.Content;
using MZikmund.Web.Core.Content.About;
using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Core.Tests.Content;

public class AboutContentTests
{
	private const string BaseUrl = "https://mzikmund.dev";

	[Fact]
	public void ProfilePage_MainEntityIsTheSitePerson()
	{
		var page = AboutContent.ProfilePage(BaseUrl, SocialLinks.Urls);

		Assert.Equal("ProfilePage", (string?)page["@type"]);
		Assert.Equal(BaseUrl + "/about", (string?)page["url"]);
		var person = page["mainEntity"]!.AsObject();
		Assert.Equal("Person", (string?)person["@type"]);
		Assert.Equal(JsonLdBuilder.PersonId(BaseUrl), (string?)person["@id"]);
		Assert.Equal(SocialLinks.Urls.Count, person["sameAs"]!.AsArray().Count);
	}

	[Fact]
	public void ProfilePage_NestedPersonHasNoContextOfItsOwn()
	{
		var page = AboutContent.ProfilePage(BaseUrl, SocialLinks.Urls);

		Assert.False(page["mainEntity"]!.AsObject().ContainsKey("@context"));
	}

	[Fact]
	public void ProfilePage_SerializesWithAboutFacts()
	{
		var json = JsonLdBuilder.Serialize(AboutContent.ProfilePage(BaseUrl, SocialLinks.Urls));
		var person = JsonNode.Parse(json)!["mainEntity"]!;

		Assert.Contains("Uno Platform", person["knowsAbout"]!.AsArray().Select(node => (string?)node));
		Assert.Equal("Charles University", (string?)person["alumniOf"]!["name"]);
		Assert.Contains("MVP", (string?)person["award"]);
	}

	[Fact]
	public void Timeline_IsNewestFirst()
	{
		var startYears = AboutContent.Timeline.Select(entry => int.Parse(entry.Period[..4], System.Globalization.CultureInfo.InvariantCulture)).ToArray();

		Assert.Equal(startYears.OrderByDescending(year => year), startYears);
	}
}
