using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;

namespace MZikmund.Web.Infrastructure;

public static class StaticAssetsExtensions
{
	private const string ImmutableCacheControl = "public, max-age=31536000, immutable";
	private const string DefaultCacheControl = "public, max-age=3600";

	public static IServiceCollection AddSiteResponseCompression(this IServiceCollection services)
	{
		services.AddResponseCompression(options =>
		{
			options.EnableForHttps = true;
			options.Providers.Add<BrotliCompressionProvider>();
			options.Providers.Add<GzipCompressionProvider>();
			options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
			[
				"text/html",
				"text/css",
				"text/javascript",
				"application/javascript",
				"application/json",
				"image/svg+xml",
				"application/rss+xml",
				"application/atom+xml",
				"application/xml",
				"text/xml",
			]).Distinct();
		});
		services.Configure<BrotliCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
		services.Configure<GzipCompressionProviderOptions>(o => o.Level = CompressionLevel.Fastest);
		return services;
	}

	/// <summary>
	/// Serves wwwroot. Files requested with the <c>?v=</c> hash from asp-append-version never
	/// change under that URL, so they are cached for a year; everything else for an hour.
	/// </summary>
	public static IApplicationBuilder UseSiteStaticFiles(this IApplicationBuilder app, IFileProvider? fileProvider = null) =>
		app.UseStaticFiles(new StaticFileOptions
		{
			FileProvider = fileProvider,
			OnPrepareResponse = context =>
			{
				var isVersioned = context.Context.Request.Query.ContainsKey("v");
				context.Context.Response.Headers[HeaderNames.CacheControl] =
					isVersioned ? ImmutableCacheControl : DefaultCacheControl;
			},
		});
}
