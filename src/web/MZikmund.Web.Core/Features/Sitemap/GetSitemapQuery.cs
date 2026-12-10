using MediatR;

namespace MZikmund.Web.Core.Features.Sitemap;

/// <summary>Builds sitemap.xml. <paramref name="StaticPaths"/> are extra non-blog pages (apps, contact, ...).</summary>
public record GetSitemapQuery(string BaseUrl, IReadOnlyList<string> StaticPaths) : IRequest<string>;
