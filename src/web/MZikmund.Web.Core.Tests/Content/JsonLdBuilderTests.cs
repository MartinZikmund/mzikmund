using System.Text.Json;
using System.Text.Json.Nodes;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.Videos;
using MZikmund.Web.Core.Content;
using MZikmund.Web.Core.Content.Meta;

namespace MZikmund.Web.Core.Tests.Content;

public class JsonLdBuilderTests
{
	private const string BaseUrl = "https://example.test";

	private static JsonElement Parse(JsonNode node) =>
		JsonDocument.Parse(JsonLdBuilder.Serialize(node)).RootElement;

	[Fact]
	public void Person_ListsSameAsAndImage()
	{
		var json = Parse(JsonLdBuilder.Person(BaseUrl, SocialLinks.Urls));

		Assert.Equal("Person", json.GetProperty("@type").GetString());
		Assert.Equal("Martin Zikmund", json.GetProperty("name").GetString());
		Assert.Equal(BaseUrl + "/img/martin-zikmund.jpg", json.GetProperty("image").GetString());
		Assert.Equal(SocialLinks.Urls.Count, json.GetProperty("sameAs").GetArrayLength());
	}

	[Fact]
	public void WebSite_ReferencesPerson()
	{
		var json = Parse(JsonLdBuilder.WebSite(BaseUrl));

		Assert.Equal("WebSite", json.GetProperty("@type").GetString());
		Assert.Equal(JsonLdBuilder.PersonId(BaseUrl), json.GetProperty("publisher").GetProperty("@id").GetString());
	}

	[Fact]
	public void BlogPosting_CarriesDatesImageAndKeywords()
	{
		var post = new Post
		{
			Title = "Hello",
			RouteName = "hello",
			Abstract = "Summary",
			PublishedDate = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(1)),
			LastModifiedDate = new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero),
			Tags = [new Tag { DisplayName = "Uno" }, new Tag { DisplayName = ".NET" }],
		};

		var json = Parse(JsonLdBuilder.BlogPosting(BaseUrl, post, "https://cdn.test/hero.jpg"));

		Assert.Equal("BlogPosting", json.GetProperty("@type").GetString());
		Assert.Equal("2026-01-02T02:04:05Z", json.GetProperty("datePublished").GetString());
		Assert.Equal("2026-02-03T04:05:06Z", json.GetProperty("dateModified").GetString());
		Assert.Equal("https://cdn.test/hero.jpg", json.GetProperty("image").GetString());
		Assert.Equal("Uno, .NET", json.GetProperty("keywords").GetString());
		Assert.Equal(JsonLdBuilder.PersonId(BaseUrl), json.GetProperty("author").GetProperty("@id").GetString());
		Assert.Equal(BaseUrl + "/Blog/hello", json.GetProperty("mainEntityOfPage").GetProperty("@id").GetString());
	}

	[Fact]
	public void BlogPosting_OmitsWhatItDoesNotHave()
	{
		var json = Parse(JsonLdBuilder.BlogPosting(BaseUrl, new Post { Title = "Draft", RouteName = "draft" }, null));

		Assert.False(json.TryGetProperty("image", out _));
		Assert.False(json.TryGetProperty("datePublished", out _));
		Assert.False(json.TryGetProperty("keywords", out _));
	}

	[Fact]
	public void Serialize_CannotBreakOutOfScriptBlock()
	{
		var post = new Post { Title = "</script><script>alert(1)</script>", RouteName = "x" };

		var text = JsonLdBuilder.Serialize(JsonLdBuilder.BlogPosting(BaseUrl, post, null));

		Assert.DoesNotContain("<", text);
		Assert.Equal(post.Title, JsonDocument.Parse(text).RootElement.GetProperty("headline").GetString());
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void SoftwareApplication_OnlyClaimsOfferWhenFree(bool isFree)
	{
		var json = Parse(JsonLdBuilder.SoftwareApplication(
			BaseUrl, "App", "Desc", "/Apps/App", ["Windows", "Android"], ["https://store.test/app"], null, isFree));

		Assert.Equal("Windows, Android", json.GetProperty("operatingSystem").GetString());
		Assert.Equal(isFree, json.TryGetProperty("offers", out var offers));
		if (isFree)
		{
			Assert.Equal("0", offers.GetProperty("price").GetString());
		}
	}

	[Fact]
	public void VideoList_BuildsVideoObjects()
	{
		var video = new VideoDto
		{
			VideoId = "abc123",
			Title = "Talk",
			Description = "About things",
			ThumbnailUrl = "https://i.ytimg.com/vi/abc123/hq.jpg",
			PublishedDate = new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero),
			YouTubeUrl = "https://www.youtube.com/watch?v=abc123",
		};

		var json = Parse(JsonLdBuilder.VideoList([video]));
		var item = json.GetProperty("itemListElement")[0].GetProperty("item");

		Assert.Equal("ItemList", json.GetProperty("@type").GetString());
		Assert.Equal("VideoObject", item.GetProperty("@type").GetString());
		Assert.Equal("2026-03-04T05:06:07Z", item.GetProperty("uploadDate").GetString());
		Assert.Equal("https://www.youtube.com/embed/abc123", item.GetProperty("embedUrl").GetString());
	}
}
