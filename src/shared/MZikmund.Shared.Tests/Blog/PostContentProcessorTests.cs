using System.Text.RegularExpressions;
using MZikmund.Web.Core.Services;

namespace MZikmund.Shared.Tests.Blog;

public partial class PostContentProcessorTests
{
	private readonly PostContentProcessor _processor = new(new MarkdownConverter());

	[Fact]
	public async Task FirstImageStaysEagerAndTheRestAreLazy()
	{
		var html = await _processor.ProcessAsync("![a](https://x.test/a.png)\r\r![b](https://x.test/b.png)\r\r![c](https://x.test/c.png)");

		var tags = ImgTags(html);
		Assert.Equal(3, tags.Count);
		Assert.DoesNotContain("loading=", tags[0]);
		Assert.DoesNotContain("decoding=", tags[0]);
		Assert.All(tags.Skip(1), tag =>
		{
			Assert.Contains("loading=\"lazy\"", tag);
			Assert.Contains("decoding=\"async\"", tag);
		});
	}

	[Fact]
	public void ExistingAttributesArePreserved()
	{
		var html = PostContentProcessor.AddLazyLoadingToImages(
			"<img src=\"a\"><img src=\"b\" loading=\"eager\"><img src=\"c\" decoding=\"sync\" />");

		var tags = ImgTags(html);
		Assert.Equal("<img src=\"a\">", tags[0]);
		Assert.Equal("<img decoding=\"async\" src=\"b\" loading=\"eager\">", tags[1]);
		Assert.Equal("<img loading=\"lazy\" src=\"c\" decoding=\"sync\" />", tags[2]);
	}

	[Fact]
	public void NonImageTagsAndCodeSamplesAreUntouched()
	{
		var html = PostContentProcessor.AddLazyLoadingToImages("<p>x</p><imgx src=\"a\"><pre>&lt;img src=\"a\"&gt;</pre>");

		Assert.DoesNotContain("lazy", html);
	}

	[Fact]
	public async Task PreviewDoesNotChangeImages()
	{
		var html = await _processor.ProcessPreviewAsync("![a](https://x.test/a.png)\r\r![b](https://x.test/b.png)");

		Assert.DoesNotContain("lazy", html);
	}

	private static List<string> ImgTags(string html) =>
		ImgRegex().Matches(html).Select(m => m.Value).ToList();

	[GeneratedRegex("<img[^>]*>")]
	private static partial Regex ImgRegex();
}
