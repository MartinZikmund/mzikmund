using MZikmund.Web.Core.Features.ErrorPages;

namespace MZikmund.Web.Core.Tests.Features.ErrorPages;

public class ErrorPageContentTests
{
	[Theory]
	[InlineData(404, ErrorPageKind.NotFound)]
	[InlineData(410, ErrorPageKind.NotFound)]
	[InlineData(401, ErrorPageKind.Forbidden)]
	[InlineData(403, ErrorPageKind.Forbidden)]
	[InlineData(500, ErrorPageKind.ServerError)]
	[InlineData(501, ErrorPageKind.ServerError)]
	[InlineData(502, ErrorPageKind.Unavailable)]
	[InlineData(503, ErrorPageKind.Unavailable)]
	[InlineData(504, ErrorPageKind.Unavailable)]
	[InlineData(400, ErrorPageKind.Generic)]
	[InlineData(405, ErrorPageKind.Generic)]
	[InlineData(429, ErrorPageKind.Generic)]
	public void For_PicksTheKindFromTheStatusCode(int statusCode, ErrorPageKind expected) =>
		Assert.Equal(expected, ErrorPageContent.For(statusCode).Kind);

	[Theory]
	[InlineData(404)]
	[InlineData(403)]
	[InlineData(500)]
	[InlineData(503)]
	[InlineData(418)]
	public void For_AlwaysHasCopyAndKeepsTheStatusCode(int statusCode)
	{
		var content = ErrorPageContent.For(statusCode);

		Assert.Equal(statusCode, content.StatusCode);
		Assert.False(string.IsNullOrWhiteSpace(content.Title));
		Assert.False(string.IsNullOrWhiteSpace(content.Lead));
	}

	[Fact]
	public void For_OnlyTheNotFoundPageOffersRecentPosts()
	{
		Assert.True(ErrorPageContent.For(404).ShowRecentPosts);
		Assert.False(ErrorPageContent.For(500).ShowRecentPosts);
		Assert.False(ErrorPageContent.For(403).ShowRecentPosts);
	}

	[Fact]
	public void For_ServerErrorsShowTheRequestIdAndOffersRetry()
	{
		var content = ErrorPageContent.For(500);

		Assert.True(content.ShowRequestId);
		Assert.True(content.CanRetry);
	}

	[Theory]
	[InlineData(404)]
	[InlineData(403)]
	[InlineData(400)]
	public void For_ClientErrorsHideTheRequestId(int statusCode) =>
		Assert.False(ErrorPageContent.For(statusCode).ShowRequestId);

	[Theory]
	[InlineData(0)]
	[InlineData(200)]
	[InlineData(700)]
	public void For_OutOfRangeCodesFallBackToAServerError(int statusCode) =>
		Assert.Equal(500, ErrorPageContent.For(statusCode).StatusCode);
}
