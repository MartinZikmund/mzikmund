using MZikmund.Web.Core.Services;

namespace MZikmund.Shared.Tests.Blog;

public class PostContentProcessorDimensionTests
{
	private const string Known = "https://cdn.test/media/original/2024/05/02/a.png";
	private const string Unknown = "https://cdn.test/media/original/2024/05/02/b.png";

	private sealed class FakeProvider : IImageDimensionProvider
	{
		public List<IReadOnlyCollection<string>> Calls { get; } = new();

		public Task<IReadOnlyDictionary<string, ImageDimensions>> GetAsync(IReadOnlyCollection<string> imageUrls, CancellationToken cancellationToken = default)
		{
			Calls.Add(imageUrls);
			IReadOnlyDictionary<string, ImageDimensions> result = new Dictionary<string, ImageDimensions>
			{
				[Known] = new(1200, 600),
				["https://other.test/x.png"] = new(10, 10),
			};
			return Task.FromResult(result);
		}
	}

	private static (PostContentProcessor Processor, FakeProvider Provider) Create()
	{
		FakeProvider provider = new();
		return (new PostContentProcessor(new MarkdownConverter(), provider), provider);
	}

	[Fact]
	public async Task KnownImageGetsWidthAndHeight()
	{
		var (processor, _) = Create();

		var html = await processor.ProcessAsync($"![a]({Known})");

		Assert.Contains("width=\"1200\"", html);
		Assert.Contains("height=\"600\"", html);
	}

	[Fact]
	public async Task FirstImageGetsDimensionsToo()
	{
		var (processor, _) = Create();

		var html = await processor.ProcessAsync($"![a]({Known})\r\r![b]({Known})");

		Assert.Equal(2, html.Split("width=\"1200\"").Length - 1);
	}

	[Fact]
	public async Task UnknownImagesAreLeftAlone()
	{
		var (processor, _) = Create();

		var html = await processor.ProcessAsync($"![b]({Unknown})");

		Assert.DoesNotContain("width=", html);
		Assert.DoesNotContain("height=", html);
	}

	[Fact]
	public void ExistingWidthOrHeightWins()
	{
		var dimensions = new Dictionary<string, ImageDimensions> { [Known] = new(1200, 600) };

		var html = PostContentProcessor.AddDimensionsToImages(
			$"<img src=\"{Known}\" width=\"300\"><img height=\"50\" src=\"{Known}\">",
			dimensions);

		Assert.Equal($"<img src=\"{Known}\" width=\"300\"><img height=\"50\" src=\"{Known}\">", html);
	}

	[Fact]
	public void HtmlEncodedSrcIsMatched()
	{
		var dimensions = new Dictionary<string, ImageDimensions> { ["https://cdn.test/a.png?x=1&y=2"] = new(4, 3) };

		var html = PostContentProcessor.AddDimensionsToImages("<img src=\"https://cdn.test/a.png?x=1&amp;y=2\" alt=\"\">", dimensions);

		Assert.Contains("width=\"4\"", html);
		Assert.Contains("height=\"3\"", html);
	}

	[Fact]
	public async Task AsksTheProviderOnceForAllImages()
	{
		var (processor, provider) = Create();

		await processor.ProcessAsync($"![a]({Known})\r\r![b]({Unknown})\r\r![c]({Known})");

		var call = Assert.Single(provider.Calls);
		Assert.Equal(2, call.Count);
	}

	[Fact]
	public async Task PreviewDoesNotAskTheProvider()
	{
		var (processor, provider) = Create();

		var html = await processor.ProcessPreviewAsync($"![a]({Known})");

		Assert.Empty(provider.Calls);
		Assert.DoesNotContain("width=", html);
	}

	[Fact]
	public async Task WorksWithoutAProvider()
	{
		PostContentProcessor processor = new(new MarkdownConverter());

		var html = await processor.ProcessAsync($"![a]({Known})");

		Assert.Contains("<img", html);
	}
}
