using System.Text;
using MZikmund.Web.Core.Features.Speaking;

namespace MZikmund.Web.Core.Tests.Features.Speaking;

public class JsonSpeakingCatalogSourceTests
{
	[Fact]
	public void Parse_ReadsTalksAndSessions()
	{
		const string json = """
			{
			  // Comments and trailing commas are allowed, the file is edited by hand.
			  "talks": [
			    {
			      "title": "C# Has Changed. Have You?",
			      "event": "Example Conf 2026",
			      "eventUrl": "https://example.com/",
			      "city": "Prague",
			      "country": "Czechia",
			      "date": "2026-03-14",
			      "abstract": "Speed-running new C# features.",
			      "topics": ["C#", ".NET"],
			      "recordingUrl": "https://www.youtube.com/watch?v=abc",
			      "todo": "check the slides link",
			      "sources": ["https://example.com/agenda"],
			    },
			  ],
			  "sessions": [ { "title": "The Ultimate C# Trivia", "isWorkshop": false, "topics": ["C#"] } ],
			}
			""";

		var catalog = Parse(json);

		var talk = Assert.Single(catalog.Talks);
		Assert.Equal("C# Has Changed. Have You?", talk.Title);
		Assert.Equal(new DateOnly(2026, 3, 14), talk.Date);
		Assert.Equal(["C#", ".NET"], talk.Topics);
		Assert.Equal("https://www.youtube.com/watch?v=abc", talk.RecordingUrl);
		Assert.Null(talk.SlidesUrl);
		Assert.Equal("check the slides link", talk.Todo);
		Assert.Equal("Prague, Czechia", talk.Location);
		Assert.Equal("The Ultimate C# Trivia", Assert.Single(catalog.Sessions).Title);
	}

	[Fact]
	public void Parse_OnlineTalk_ReportsOnlineLocation()
	{
		var catalog = Parse("""{ "talks": [ { "title": "T", "event": "E", "date": "2022-01-20", "isOnline": true, "city": "Ignored" } ] }""");

		Assert.Equal("Online", catalog.Talks[0].Location);
	}

	[Fact]
	public void Parse_TalkWithoutTitle_IsAnEventOnlyAppearance()
	{
		var talk = Parse("""{ "$comment": "notes", "talks": [ { "event": "NDC Copenhagen 2022", "date": "2022-05-01", "dateIsApproximate": true } ] }""").Talks[0];

		Assert.Null(talk.Title);
		Assert.Equal("NDC Copenhagen 2022", talk.DisplayTitle);
		Assert.True(talk.DateIsApproximate);
		Assert.Empty(talk.Topics);
	}

	[Fact]
	public void Parse_EmptyDocument_GivesEmptyCatalog()
	{
		var catalog = Parse("{}");

		Assert.Empty(catalog.Talks);
		Assert.Empty(catalog.Sessions);
	}

	[Theory]
	[InlineData("""{ "talks": [ { "title": "T", "event": "E" } ] }""")]
	[InlineData("""{ "talks": [ { "title": "T", "event": " ", "date": "2022-01-20" } ] }""")]
	[InlineData("""{ "talks": [ { "title": "", "event": "E", "date": "2022-01-20" } ] }""")]
	[InlineData("""{ "talks": [ { "title": "T", "event": "E", "date": "2022-01-20", "slidesUrl": "/slides.pdf" } ] }""")]
	[InlineData("""{ "talks": [ { "title": "T", "event": "E", "date": "2022-01-20", "codeUrl": "javascript:alert(1)" } ] }""")]
	[InlineData("""{ "talks": [ { "title": "T", "event": "E", "date": "20 January 2022" } ] }""")]
	[InlineData("""{ "sessions": [ { "title": " " } ] }""")]
	[InlineData("not json")]
	public void Parse_InvalidData_Throws(string json) => Assert.Throws<InvalidDataException>(() => Parse(json));

	[Fact]
	public async Task GetCatalogAsync_LoadsTheEmbeddedFile()
	{
		var catalog = await new JsonSpeakingCatalogSource().GetCatalogAsync();

		Assert.NotEmpty(catalog.Talks);
		Assert.NotEmpty(catalog.Sessions);
		Assert.All(catalog.Talks.Where(talk => talk.Title is not null), talk => Assert.NotEmpty(talk.Topics));
	}

	[Fact]
	public async Task GetCatalogAsync_ReturnsTheSameInstanceEachTime()
	{
		JsonSpeakingCatalogSource source = new();

		Assert.Same(await source.GetCatalogAsync(), await source.GetCatalogAsync());
	}

	private static SpeakingCatalog Parse(string json)
	{
		using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));
		return JsonSpeakingCatalogSource.Parse(stream);
	}
}
