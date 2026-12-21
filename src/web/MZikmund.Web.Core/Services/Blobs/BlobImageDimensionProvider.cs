using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MZikmund.DataContracts.Blobs;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Services.Blobs;

/// <summary>
/// Maps image URLs under our media container to the dimensions stored for the uploaded image.
/// Only the original's size is stored; resized variants and thumbnails keep its aspect ratio.
/// </summary>
public partial class BlobImageDimensionProvider : IImageDimensionProvider
{
	private static readonly TimeSpan HitTtl = TimeSpan.FromHours(1);
	private static readonly TimeSpan MissTtl = TimeSpan.FromMinutes(2);

	private readonly IServiceScopeFactory _scopeFactory;
	private readonly IBlobUrlProvider _blobUrlProvider;
	private readonly ICache _cache;

	public BlobImageDimensionProvider(IServiceScopeFactory scopeFactory, IBlobUrlProvider blobUrlProvider, ICache cache)
	{
		_scopeFactory = scopeFactory;
		_blobUrlProvider = blobUrlProvider;
		_cache = cache;
	}

	private sealed record CacheEntry(ImageDimensions? Dimensions);

	private sealed record Target(string Url, string Exact, string? Logical, int? VariantWidth, bool IsThumbnail);

	public async Task<IReadOnlyDictionary<string, ImageDimensions>> GetAsync(IReadOnlyCollection<string> imageUrls, CancellationToken cancellationToken = default)
	{
		Dictionary<string, ImageDimensions> result = new();
		List<Target> pending = new();

		foreach (var url in imageUrls.Distinct())
		{
			if (await _cache.GetAsync<CacheEntry>(CacheKey(url), cancellationToken) is { } cached)
			{
				if (cached.Dimensions is { } dimensions)
				{
					result[url] = dimensions;
				}
			}
			else if (ToTarget(url) is { } target)
			{
				pending.Add(target);
			}
		}

		if (pending.Count == 0)
		{
			return result;
		}

		var paths = pending.SelectMany(t => new[] { t.Exact, t.Logical }).OfType<string>().Distinct().ToList();
		using var scope = _scopeFactory.CreateScope();
		var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
		var rows = await db.BlobMetadata
			.Where(b => b.Kind == BlobKind.Image && b.Width != null && b.Height != null && paths.Contains(b.BlobPath))
			.Select(b => new { b.BlobPath, Width = b.Width!.Value, Height = b.Height!.Value })
			.ToDictionaryAsync(b => b.BlobPath, b => new ImageDimensions(b.Width, b.Height), cancellationToken);

		foreach (var target in pending)
		{
			var dimensions = Resolve(target, rows);
			if (dimensions is { } found)
			{
				result[target.Url] = found;
			}

			await _cache.SetAsync(CacheKey(target.Url), new CacheEntry(dimensions), dimensions is null ? MissTtl : HitTtl, cancellationToken);
		}

		return result;
	}

	private static ImageDimensions? Resolve(Target target, Dictionary<string, ImageDimensions> rows)
	{
		if (rows.TryGetValue(target.Exact, out var exact))
		{
			return exact;
		}

		if (target.Logical is null || !rows.TryGetValue(target.Logical, out var original))
		{
			return null;
		}

		if (target.VariantWidth is not { } width)
		{
			return original;
		}

		// A resized copy only exists when the original is wider; thumbnails are always made.
		if (!target.IsThumbnail && width >= original.Width)
		{
			return null;
		}

		var height = Math.Max(1, (int)Math.Round(original.Height * (double)width / original.Width));
		return new ImageDimensions(width, height);
	}

	private Target? ToTarget(string url)
	{
		if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
		{
			return null;
		}

		var root = _blobUrlProvider.GetUrl(BlobKind.Image, "");
		if (!root.IsBaseOf(uri))
		{
			return null;
		}

		var rootPath = root.AbsolutePath.TrimEnd('/') + "/";
		if (!uri.AbsolutePath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}

		var relative = Uri.UnescapeDataString(uri.AbsolutePath[rootPath.Length..]);
		if (relative.StartsWith("original/", StringComparison.Ordinal))
		{
			return new Target(url, relative, relative["original/".Length..], null, false);
		}

		if (relative.StartsWith("thumbnail/", StringComparison.Ordinal))
		{
			return new Target(url, relative, relative["thumbnail/".Length..], (int)ImageVariantHelper.ThumbnailWidth, true);
		}

		if (relative.StartsWith("resized/", StringComparison.Ordinal) && ResizedNameRegex().Match(relative) is { Success: true } match)
		{
			var logical = relative["resized/".Length..match.Index] + match.Groups["ext"].Value;
			return new Target(url, relative, logical, int.Parse(match.Groups["width"].Value, CultureInfo.InvariantCulture), false);
		}

		return new Target(url, relative, null, null, false);
	}

	private static string CacheKey(string url) => "image-dimensions:" + url;

	// "{name}-{width}.{ext}" as written by the upload handler.
	[GeneratedRegex(@"-(?<width>\d+)(?<ext>\.[^./]*)?$")]
	private static partial Regex ResizedNameRegex();
}
