using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MZikmund.Web.Core.Services.Blobs;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.Blobs;

/// <summary>
/// Fills in missing pixel sizes for image blobs that were uploaded before dimensions were stored.
/// </summary>
public class ImageDimensionBackfiller
{
	private static readonly string[] VariantPrefixes = { "original/", "resized/", "thumbnail/" };

	private readonly DatabaseContext _dbContext;
	private readonly IBlobStorage _blobStorage;
	private readonly ILogger<ImageDimensionBackfiller> _logger;

	public ImageDimensionBackfiller(DatabaseContext dbContext, IBlobStorage blobStorage, ILogger<ImageDimensionBackfiller> logger)
	{
		_dbContext = dbContext;
		_blobStorage = blobStorage;
		_logger = logger;
	}

	/// <summary>
	/// Processes up to <paramref name="batchSize"/> images without dimensions. Blobs that cannot be read
	/// are logged and their ids added to <paramref name="skipIds"/>. Returns how many were filled in.
	/// </summary>
	public async Task<int> RunBatchAsync(int batchSize, ISet<Guid> skipIds, CancellationToken cancellationToken)
	{
		var skip = skipIds.ToArray();
		var rows = await _dbContext.BlobMetadata
			.Where(b => b.Kind == BlobKind.Image && b.Width == null && !skip.Contains(b.Id))
			.OrderBy(b => b.Id)
			.Take(batchSize)
			.ToListAsync(cancellationToken);

		var filled = 0;
		foreach (var row in rows)
		{
			try
			{
				await using var stream = await _blobStorage.OpenReadAsync(BlobKind.Image, GetBlobName(row.BlobPath), cancellationToken);
				var (width, height) = ImageSizeReader.Read(stream);
				row.Width = width;
				row.Height = height;
				filled++;
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogWarning(ex, "Could not read image dimensions of {BlobPath}, skipping it", row.BlobPath);
				skipIds.Add(row.Id);
			}
		}

		await _dbContext.SaveChangesAsync(cancellationToken);
		return filled;
	}

	// Rows from the logical upload name the image without a variant folder; the original lives under "original/".
	private static string GetBlobName(string blobPath) =>
		VariantPrefixes.Any(p => blobPath.StartsWith(p, StringComparison.Ordinal)) ? blobPath : "original/" + blobPath;
}
