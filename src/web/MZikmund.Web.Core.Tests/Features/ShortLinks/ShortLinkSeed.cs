using Microsoft.Extensions.Options;
using Moq;
using MZikmund.Web.Configuration;
using MZikmund.Web.Configuration.ConfigSections;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Tests.Features.ShortLinks;

internal static class ShortLinkSeed
{
	public static readonly DateTimeOffset Now = new(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);

	public static IDateProvider DateProvider()
	{
		Mock<IDateProvider> provider = new();
		provider.SetupGet(p => p.UtcNow).Returns(Now);
		provider.SetupGet(p => p.Now).Returns(Now);
		return provider.Object;
	}

	public static ISiteConfiguration Site()
	{
		Mock<ISiteConfiguration> site = new();
		site.SetupGet(s => s.General).Returns(new GeneralOptions { Url = new Uri("https://mzikmund.dev") });
		return site.Object;
	}

	public static IOptions<ShortLinksOptions> Options() =>
		Microsoft.Extensions.Options.Options.Create(new ShortLinksOptions { Host = "mzik.dev" });

	public static PostEntity AddPost(
		DatabaseContext db,
		string routeName = "hello-world",
		PostStatus status = PostStatus.Published,
		DateTimeOffset? publishedDate = null)
	{
		PostEntity post = new()
		{
			Id = Guid.NewGuid(),
			Title = "Hello world",
			RouteName = routeName,
			LanguageCode = "en-US",
			Content = "content",
			Abstract = "abstract",
			Status = status,
			CreatedDate = Now.AddDays(-30),
			PublishedDate = publishedDate ?? Now.AddDays(-30),
		};
		db.Post.Add(post);
		return post;
	}

	public static ShortLinkEntity AddLink(
		DatabaseContext db,
		string slug,
		string? targetUrl = "https://example.com/",
		Guid? postId = null,
		bool isPermanent = false)
	{
		ShortLinkEntity link = new()
		{
			Id = Guid.NewGuid(),
			Slug = slug,
			TargetUrl = postId is null ? targetUrl : null,
			PostId = postId,
			IsPermanent = isPermanent,
			CreatedOn = Now.UtcDateTime.AddDays(-1),
		};
		db.ShortLink.Add(link);
		return link;
	}
}
