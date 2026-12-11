using System.Text.Json;
using MZikmund.Api.Serialization;
using MZikmund.DataContracts;
using MZikmund.DataContracts.Apps;
using MZikmund.DataContracts.Blog.Comments;
using MZikmund.DataContracts.Search;
using MZikmund.DataContracts.Speaking;
using Refit;

namespace MZikmund.Web.Tests.Serialization;

public class MZikmundApiSerializerContextTests
{
	[Theory]
	[InlineData(typeof(CommentDto))]
	[InlineData(typeof(CommentDto[]))]
	[InlineData(typeof(IEnumerable<CommentDto>))]
	[InlineData(typeof(PagedResponse<CommentDto>))]
	[InlineData(typeof(ApiResponse<CommentDto>))]
	[InlineData(typeof(ApiResponse<PagedResponse<CommentDto>>))]
	[InlineData(typeof(CreateCommentRequest))]
	[InlineData(typeof(UpdateCommentRequest))]
	[InlineData(typeof(ReportCommentRequest))]
	[InlineData(typeof(CommentModerationDto))]
	[InlineData(typeof(CommentModerationDto[]))]
	[InlineData(typeof(IEnumerable<CommentModerationDto>))]
	[InlineData(typeof(PagedResponse<CommentModerationDto>))]
	[InlineData(typeof(ApiResponse<PagedResponse<CommentModerationDto>>))]
	[InlineData(typeof(CommentReportDto))]
	[InlineData(typeof(CommentReportDto[]))]
	[InlineData(typeof(IEnumerable<CommentReportDto>))]
	[InlineData(typeof(PagedResponse<CommentReportDto>))]
	[InlineData(typeof(ApiResponse<PagedResponse<CommentReportDto>>))]
	[InlineData(typeof(CommentStatus))]
	[InlineData(typeof(CommentReportReason))]
	[InlineData(typeof(CommentSortOrder))]
	[InlineData(typeof(int))]
	[InlineData(typeof(ApiResponse<int>))]
	[InlineData(typeof(ApiResponse<object?>))]
	public void Default_HasTypeInfoForEveryCommentTypeCrossingRefit(Type type)
	{
		// Arrange
		var context = MZikmundApiSerializerContext.Default;

		// Act
		var typeInfo = context.GetTypeInfo(type);

		// Assert
		Assert.NotNull(typeInfo);
	}

	[Fact]
	public void CommentModerationDto_RoundTripsWithItsAuthorId()
	{
		// Arrange
		var authorId = Guid.NewGuid();
		CommentModerationDto dto = new(CreateDto(), authorId);

		// Act
		var json = JsonSerializer.Serialize(dto, MZikmundApiSerializerContext.Default.CommentModerationDto);
		var roundTripped = JsonSerializer.Deserialize(json, MZikmundApiSerializerContext.Default.CommentModerationDto);

		// Assert
		Assert.Equal(authorId, roundTripped!.AuthorId);
		Assert.Equal("Martin", roundTripped.AuthorDisplayName);
	}

	[Fact]
	public void CommentDto_NeverCarriesAnAuthorId()
	{
		// Arrange
		var dto = CreateDto();

		// Act
		var json = JsonSerializer.Serialize(dto, MZikmundApiSerializerContext.Default.CommentDto);

		// Assert
		Assert.DoesNotContain("authorId", json, StringComparison.OrdinalIgnoreCase);
	}

	[Theory]
	[InlineData(typeof(SearchResponse))]
	[InlineData(typeof(ApiResponse<SearchResponse>))]
	[InlineData(typeof(SearchResultItem))]
	[InlineData(typeof(SearchTopic))]
	[InlineData(typeof(SearchTextSegment))]
	[InlineData(typeof(SearchResultKind))]
	[InlineData(typeof(SearchTopicKind))]
	public void Default_HasTypeInfoForEverySearchTypeCrossingRefit(Type type) =>
		Assert.NotNull(MZikmundApiSerializerContext.Default.GetTypeInfo(type));

	[Fact]
	public void SearchResponse_RoundTripsTheShapeTheWebApiSends()
	{
		// What ASP.NET Core emits: camelCase with enums as strings.
		const string json = """
			{"query":"uno","totalCount":1,
			 "results":[{"kind":"Post","id":"8a2f0c0e-6a4e-4f0e-9a43-0d6f0c1d2e3f","title":"Uno tips",
			   "titleSegments":[{"text":"Uno","isMatch":true},{"text":" tips","isMatch":false}],
			   "url":"/blog/uno-tips","publishedDate":"2026-12-01T10:00:00+00:00","category":"Uno Platform",
			   "categoryUrl":"/blog/categories/uno-platform","excerpt":[{"text":"All about ","isMatch":false}]}],
			 "topics":[{"kind":"Category","displayName":"Uno Platform","routeName":"uno-platform","url":"/blog/categories/uno-platform","postCount":3}]}
			""";

		var response = JsonSerializer.Deserialize(json, MZikmundApiSerializerContext.Default.SearchResponse)!;

		var result = Assert.Single(response.Results);
		Assert.Equal(SearchResultKind.Post, result.Kind);
		Assert.Equal(new SearchTextSegment("Uno", true), result.TitleSegments[0]);
		Assert.Equal("Uno Platform", result.Category);
		var topic = Assert.Single(response.Topics);
		Assert.Equal(SearchTopicKind.Category, topic.Kind);
		Assert.Equal(3, topic.PostCount);
	}

	[Theory]
	[InlineData(typeof(AppDto))]
	[InlineData(typeof(List<AppDto>))]
	[InlineData(typeof(ApiResponse<List<AppDto>>))]
	[InlineData(typeof(AppStoreLinkDto))]
	[InlineData(typeof(AppStoreKind))]
	[InlineData(typeof(SpeakingDto))]
	[InlineData(typeof(ApiResponse<SpeakingDto>))]
	[InlineData(typeof(TalkDto))]
	[InlineData(typeof(TalkYearDto))]
	[InlineData(typeof(TalkTopicDto))]
	[InlineData(typeof(SpeakingSessionDto))]
	public void Default_HasTypeInfoForEveryAppAndSpeakingTypeCrossingRefit(Type type) =>
		Assert.NotNull(MZikmundApiSerializerContext.Default.GetTypeInfo(type));

	[Fact]
	public void Apps_RoundTripTheShapeTheWebApiSends()
	{
		const string json = """
			[{"slug":"Stopwatch","name":"Fluent Stopwatch","tagline":"Laps.","accentColor":"#8a3d9c",
			  "iconUrl":"/apps/stopwatch/icon.png","pageUrl":"/Apps/Stopwatch","platforms":["Windows","Web"],
			  "storeLinks":[{"store":"Web","url":"https://fluentstopwatch.uno"}],"liveDemoUrl":"https://fluentstopwatch.uno"}]
			""";

		var app = Assert.Single(JsonSerializer.Deserialize(json, MZikmundApiSerializerContext.Default.ListAppDto)!);

		Assert.Equal("Fluent Stopwatch", app.Name);
		Assert.Equal(new AppStoreLinkDto(AppStoreKind.Web, "https://fluentstopwatch.uno"), Assert.Single(app.StoreLinks));
		Assert.Equal("https://fluentstopwatch.uno", app.LiveDemoUrl);
	}

	[Fact]
	public void Speaking_RoundTripsTheShapeTheWebApiSends()
	{
		const string json = """
			{"upcoming":[],
			 "pastByYear":[{"year":2025,"talks":[{"title":null,"displayTitle":"NDC Oslo","event":"NDC Oslo","eventUrl":null,
			   "location":"Oslo, Norway","isOnline":false,"date":"2025-06-01","dateIsApproximate":true,"abstract":null,
			   "topics":["C#"],"slidesUrl":null,"recordingUrl":"https://example.test/v","codeUrl":null}]}],
			 "topics":[{"name":"C#","slug":"csharp","count":1}],
			 "sessions":[{"title":"Workshop","summary":null,"isWorkshop":true,"topics":[]}]}
			""";

		var speaking = JsonSerializer.Deserialize(json, MZikmundApiSerializerContext.Default.SpeakingDto)!;

		var talk = speaking.PastByYear.Single().Talks.Single();
		Assert.Equal(new DateOnly(2025, 6, 1), talk.Date);
		Assert.True(talk.DateIsApproximate);
		Assert.Equal("https://example.test/v", talk.RecordingUrl);
		Assert.Equal("csharp", speaking.Topics.Single().Slug);
		Assert.True(speaking.Sessions.Single().IsWorkshop);
	}

	private static CommentDto CreateDto() => new()
	{
		Id = Guid.NewGuid(),
		PostId = Guid.NewGuid(),
		AuthorDisplayName = "Martin",
		AuthorIsAdmin = true,
		Content = "Hi",
		ContentHtml = "<p>Hi</p>",
		Status = CommentStatus.Visible,
		CreatedOn = new DateTime(2026, 8, 11, 10, 0, 0, DateTimeKind.Utc),
		UpvoteCount = 0,
		ReplyCount = 0,
		HasUpvoted = false,
		IsOwn = false,
	};
}
