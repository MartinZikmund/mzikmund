namespace MZikmund.Web.Core.Features.Sitemap;

public record SitemapPost(string RouteName, DateTimeOffset? LastModifiedDate, DateTimeOffset? PublishedDate);
