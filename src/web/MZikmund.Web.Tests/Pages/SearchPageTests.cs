using MediatR;
using Moq;
using MZikmund.DataContracts.Search;
using MZikmund.Web.Apps;
using MZikmund.Web.Core.Features.Search;
using MZikmund.Web.Helpers;
using MZikmund.Web.Infrastructure;
using MZikmund.Web.Pages;

namespace MZikmund.Web.Tests.Pages;

public class SearchPageTests
{
	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("   ")]
	public async Task OnGet_WithoutAQuery_DoesNotSearch(string? query)
	{
		Mock<IMediator> mediator = new();
		SearchModel model = new(mediator.Object) { Query = query };

		await model.OnGetAsync(CancellationToken.None);

		Assert.Null(model.Response);
		Assert.Equal(0, model.PageCount);
		mediator.VerifyNoOtherCalls();
	}

	[Theory]
	[InlineData(1, 0)]
	[InlineData(3, 20)]
	[InlineData(-4, 0)]
	[InlineData(500, 90)]
	public async Task OnGet_SearchesTheRequestedPageWithinBounds(int pageNumber, int expectedSkip)
	{
		Mock<IMediator> mediator = new();
		mediator
			.Setup(m => m.Send(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(Response("uno", totalCount: 35));
		SearchModel model = new(mediator.Object) { Query = "  uno ", PageNumber = pageNumber };

		await model.OnGetAsync(CancellationToken.None);

		mediator.Verify(m => m.Send(new SearchQuery("uno", expectedSkip, SearchModel.PageSize, 6), It.IsAny<CancellationToken>()), Times.Once);
		Assert.Equal("uno", model.Query);
		Assert.Equal(4, model.PageCount);
	}

	[Fact]
	public async Task PageCount_IsCapped()
	{
		Mock<IMediator> mediator = new();
		mediator
			.Setup(m => m.Send(It.IsAny<SearchQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(Response("a", totalCount: 5000));
		SearchModel model = new(mediator.Object) { Query = "a" };

		await model.OnGetAsync(CancellationToken.None);

		Assert.Equal(10, model.PageCount);
	}

	[Fact]
	public void PageUrl_EncodesTheQueryAndOmitsTheFirstPageNumber()
	{
		SearchModel model = new(Mock.Of<IMediator>()) { Query = "c# & <uno>" };

		Assert.Equal("/search?q=c%23%20%26%20%3Cuno%3E", model.PageUrl(1));
		Assert.Equal("/search?q=c%23%20%26%20%3Cuno%3E&pageNumber=2", model.PageUrl(2));
	}

	[Fact]
	public void Highlight_WrapsMatchesInMarkWithoutAddingWhitespace()
	{
		var html = SearchHtml.Highlight([new("Uno", true), new(" Platform ", false), new("nav", true), new(".", false)]).ToString();

		Assert.Equal("<mark>Uno</mark> Platform <mark>nav</mark>.", html);
	}

	[Fact]
	public void Highlight_EncodesEveryRun()
	{
		var html = SearchHtml.Highlight(
			[
				new("<script>alert(1)</script>", false),
				new("<img src=x onerror=alert(1)>", true),
				new("\" & '", false),
			]).ToString()!;

		Assert.DoesNotContain("<script", html);
		Assert.DoesNotContain("<img", html);
		Assert.DoesNotContain("\"", html);
		Assert.Equal(1, html.Split("<mark>").Length - 1);
		Assert.StartsWith("&lt;script&gt;alert(1)&lt;/script&gt;<mark>&lt;img src=x onerror=alert(1)&gt;</mark>", html);
	}

	[Fact]
	public void Apps_BecomeSearchEntriesPointingAtTheirPages()
	{
		var entries = AppCatalog.All.Select(SiteSearchExtensions.ToSearchEntry).ToList();

		Assert.Equal(AppCatalog.All.Count, entries.Count);
		Assert.All(entries, entry =>
		{
			Assert.StartsWith("/apps/", entry.Url);
			Assert.Equal(entry.Url.ToLowerInvariant(), entry.Url);
			Assert.NotEmpty(entry.Title);
			Assert.NotEmpty(entry.Description);
		});
		Assert.Contains(entries, entry => entry.Title == "Merry Countdown" && entry.Url == "/apps/merrycountdown");
	}

	private static SearchResponse Response(string query, int totalCount) =>
		new() { Query = query, TotalCount = totalCount, Results = [], Topics = [] };
}
