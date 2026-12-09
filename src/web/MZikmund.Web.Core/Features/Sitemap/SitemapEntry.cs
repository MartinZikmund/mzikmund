namespace MZikmund.Web.Core.Features.Sitemap;

public record SitemapEntry(string Path, DateTimeOffset? LastModified = null);
