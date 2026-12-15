using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Core.Features.Comments;
using MZikmund.Web.Core.Features.Posts;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Pages.Blog;
using MZikmund.Web.Services;

namespace MZikmund.Web.Tests.Pages;

public class PostModelTests
{
	[Fact]
	public async Task OnGet_WhenLoadingCommentsThrows_RendersThePostWithoutComments()
	{
		// Arrange
		var model = CreateModel(new InvalidOperationException("boom"));

		// Act
		await model.OnGet("a-post", null, null);

		// Assert
		Assert.Equal("Title", model.BlogPost.Title);
		Assert.Null(model.CommentsSection);
	}

	[Fact]
	public async Task OnGet_EstimatesTheReadingTime()
	{
		var model = CreateModel(new InvalidOperationException("boom"), string.Join(' ', Enumerable.Repeat("word", 500)));

		await model.OnGet("a-post", null, null);

		Assert.Equal(3, model.ReadingTimeMinutes);
	}

	[Fact]
	public async Task OnGet_SharesThePostsShortLink()
	{
		Post post = new() { Id = Guid.NewGuid(), Title = "Title", Content = "body" };
		var mediator = MediatorFor(post);
		mediator
			.Setup(x => x.Send(new GetPostShortLinkQuery(post.Id), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new ShortLink { Slug = "ab3d", ShortUrl = "https://mzik.dev/ab3d" });
		var model = CreateModel(mediator, Processor());

		await model.OnGet("a-post", null, null);

		Assert.Equal("https://mzik.dev/ab3d", model.ShareUrl);
	}

	[Fact]
	public async Task OnGet_WhenThePostHasNoShortLink_SharesItsOwnUrl()
	{
		Post post = new() { Id = Guid.NewGuid(), Title = "Title", Content = "body" };
		var model = CreateModel(MediatorFor(post), Processor());

		await model.OnGet("a-post", null, null);

		Assert.Null(model.ShareUrl);
	}

	[Fact]
	public async Task OnGet_WhenTheShortLinkFails_RendersThePostAndSharesItsOwnUrl()
	{
		Post post = new() { Id = Guid.NewGuid(), Title = "Title", Content = "body" };
		var mediator = MediatorFor(post);
		mediator
			.Setup(x => x.Send(It.IsAny<GetPostShortLinkQuery>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("db down"));
		var model = CreateModel(mediator, Processor());

		var result = await model.OnGet("a-post", null, null);

		Assert.IsType<Microsoft.AspNetCore.Mvc.RazorPages.PageResult>(result);
		Assert.Null(model.ShareUrl);
	}

	private static Mock<IMediator> MediatorFor(Post post)
	{
		Mock<IMediator> mediator = new();
		mediator
			.Setup(x => x.Send(It.IsAny<GetPostByRouteNameQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(post);
		return mediator;
	}

	private static Mock<IPostContentProcessor> Processor()
	{
		Mock<IPostContentProcessor> processor = new();
		processor.Setup(x => x.ProcessAsync(It.IsAny<string>())).ReturnsAsync("<p>body</p>");
		return processor;
	}

	[Fact]
	public async Task OnGet_WhenThePostDoesNotExist_ReturnsNotFound()
	{
		// Arrange
		Mock<IMediator> mediator = new();
		mediator
			.Setup(x => x.Send(It.IsAny<GetPostByRouteNameQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync((Post?)null);
		Mock<IPostContentProcessor> processor = new(MockBehavior.Strict);
		var model = CreateModel(mediator, processor);

		// Act
		var result = await model.OnGet("missing-post", null, null);

		// Assert
		Assert.IsType<NotFoundResult>(result);
	}

	[Fact]
	public async Task OnGet_WhenLoadingCommentsIsCancelled_Propagates()
	{
		// Arrange
		var model = CreateModel(new OperationCanceledException());

		// Act & Assert
		await Assert.ThrowsAsync<OperationCanceledException>(() => model.OnGet("a-post", null, null));
	}

	private static PostModel CreateModel(Exception commentsFailure, string content = "body")
	{
		Mock<IMediator> mediator = new();
		mediator
			.Setup(x => x.Send(It.IsAny<GetPostByRouteNameQuery>(), It.IsAny<CancellationToken>()))
			.ReturnsAsync(new Post { Id = Guid.NewGuid(), Title = "Title", Content = content });
		mediator
			.Setup(x => x.Send(It.IsAny<GetPostCommentsQuery>(), It.IsAny<CancellationToken>()))
			.ThrowsAsync(commentsFailure);

		Mock<IPostContentProcessor> processor = new();
		processor.Setup(x => x.ProcessAsync(It.IsAny<string>())).ReturnsAsync("<p>body</p>");

		return CreateModel(mediator, processor);
	}

	private static PostModel CreateModel(Mock<IMediator> mediator, Mock<IPostContentProcessor> processor)
	{
		return new PostModel(
			new Mock<IHostEnvironment>().Object,
			mediator.Object,
			processor.Object,
			new InArticleAdInjector(Options.Create(new AdsOptions())),
			new ReadingTimeProvider(new Cache(new MemoryCache(new MemoryCacheOptions()))),
			Options.Create(new CommentsOptions { Enabled = true }),
			Options.Create(new SupabaseOptions()),
			Options.Create(new TurnstileOptions()),
			NullLogger<PostModel>.Instance);
	}
}
