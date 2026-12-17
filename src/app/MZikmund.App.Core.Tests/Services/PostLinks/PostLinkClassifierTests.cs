using MZikmund.Services.PostLinks;

namespace MZikmund.App.Core.Tests.Services.PostLinks;

public class PostLinkClassifierTests
{
	private static readonly Uri _web = new("https://example.test/");
	private static readonly Uri _embed = new("https://example.test/embed/post/6f1a0d2e-5b0c-4c52-9a53-0b1f6d2a7c11");

	private static PostLinkAction Classify(string candidate) =>
		PostLinkClassifier.Classify(_embed, _web, new Uri(candidate));

	[Theory]
	[InlineData("https://example.test/embed/post/6f1a0d2e-5b0c-4c52-9a53-0b1f6d2a7c11")]
	[InlineData("https://example.test/embed/post/6f1a0d2e-5b0c-4c52-9a53-0b1f6d2a7c11#some-heading")]
	[InlineData("about:blank")]
	public void Classify_AllowsTheEmbedItselfAndItsAnchors(string candidate) =>
		Assert.Equal(PostLinkKind.Allow, Classify(candidate).Kind);

	[Theory]
	[InlineData("https://example.test/blog/my-post", "my-post")]
	[InlineData("https://example.test/Blog/My-Post/", "My-Post")]
	[InlineData("https://example.test/blog/my-post#comments", "my-post")]
	[InlineData("https://example.test/blog/my-post?utm=x", "my-post")]
	public void Classify_OpensBlogPostsNatively(string candidate, string routeName)
	{
		var action = Classify(candidate);

		Assert.Equal(PostLinkKind.OpenPost, action.Kind);
		Assert.Equal(routeName, action.RouteName);
	}

	[Theory]
	[InlineData("https://example.test/blog/categories/uno")]
	[InlineData("https://example.test/blog/categories")]
	[InlineData("https://example.test/blog/tags")]
	[InlineData("https://example.test/blog/preview/6f1a0d2e-5b0c-4c52-9a53-0b1f6d2a7c11")]
	[InlineData("https://example.test/blog")]
	[InlineData("https://example.test/about")]
	[InlineData("https://example.test/embed/post/00000000-0000-0000-0000-000000000001")]
	[InlineData("https://other.test/blog/my-post")]
	[InlineData("https://example.test:8443/blog/my-post")]
	[InlineData("https://github.com/MartinZikmund")]
	[InlineData("mailto:martin@example.test")]
	public void Classify_OpensEverythingElseInTheBrowser(string candidate)
	{
		var action = Classify(candidate);

		Assert.Equal(PostLinkKind.OpenExternal, action.Kind);
		Assert.Equal(new Uri(candidate), action.Uri);
	}

	[Theory]
	[InlineData("javascript:alert(1)")]
	[InlineData("data:text/html,hi")]
	[InlineData("file:///C:/secret.txt")]
	public void Classify_IgnoresSchemesThatShouldNotLeaveTheView(string candidate) =>
		Assert.Equal(PostLinkKind.Ignore, Classify(candidate).Kind);
}
