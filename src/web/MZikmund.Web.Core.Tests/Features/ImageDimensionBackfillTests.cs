using ImageMagick;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MZikmund.Web.Core.Features.Blobs;
using MZikmund.Web.Core.Services.Blobs;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Tests.Features;

public sealed class ImageDimensionBackfillTests : IDisposable
{
	private readonly CommentsDbFixture _fixture = new();
	private readonly Mock<IBlobStorage> _storage = new();

	internal static byte[] Png(uint width, uint height)
	{
		using MagickImage image = new(MagickColors.Red, width, height);
		return image.ToByteArray(MagickFormat.Png);
	}

	private Guid Add(string path, BlobKind kind = BlobKind.Image, int? width = null)
	{
		using var db = _fixture.CreateContext();
		var id = Guid.NewGuid();
		db.BlobMetadata.Add(new BlobMetadataEntity { Id = id, Kind = kind, BlobPath = path, FileName = Path.GetFileName(path), Width = width, Height = width });
		db.SaveChanges();
		return id;
	}

	private void Serve(string blobPath, byte[] bytes) =>
		_storage.Setup(s => s.OpenReadAsync(BlobKind.Image, blobPath, It.IsAny<CancellationToken>()))
			.ReturnsAsync(() => new MemoryStream(bytes));

	private async Task<int> RunAsync(ISet<Guid>? skip = null, int batchSize = 10)
	{
		using var db = _fixture.CreateContext();
		ImageDimensionBackfiller backfiller = new(db, _storage.Object, NullLogger<ImageDimensionBackfiller>.Instance);
		return await backfiller.RunBatchAsync(batchSize, skip ?? new HashSet<Guid>(), CancellationToken.None);
	}

	[Fact]
	public async Task FillsMissingDimensionsFromTheOriginalBlob()
	{
		var id = Add("2024/05/02/a.png");
		Serve("original/2024/05/02/a.png", Png(30, 20));

		var processed = await RunAsync();

		Assert.Equal(1, processed);
		using var db = _fixture.CreateContext();
		var row = db.BlobMetadata.Single(b => b.Id == id);
		Assert.Equal(30, row.Width);
		Assert.Equal(20, row.Height);
	}

	[Fact]
	public async Task RowsThatAlreadyHaveAVariantPrefixAreReadAsIs()
	{
		var id = Add("resized/2024/05/02/a-800.png");
		Serve("resized/2024/05/02/a-800.png", Png(8, 4));

		await RunAsync();

		using var db = _fixture.CreateContext();
		Assert.Equal(8, db.BlobMetadata.Single(b => b.Id == id).Width);
	}

	[Fact]
	public async Task BrokenBlobsAreSkippedAndReported()
	{
		var broken = Add("2024/05/02/broken.png");
		var missing = Add("2024/05/02/missing.png");
		var good = Add("2024/05/02/good.png");
		Serve("original/2024/05/02/broken.png", new byte[] { 1, 2, 3 });
		_storage.Setup(s => s.OpenReadAsync(BlobKind.Image, "original/2024/05/02/missing.png", It.IsAny<CancellationToken>()))
			.ThrowsAsync(new InvalidOperationException("404"));
		Serve("original/2024/05/02/good.png", Png(5, 5));
		HashSet<Guid> skip = new();

		var processed = await RunAsync(skip);

		Assert.Equal(1, processed);
		Assert.Contains(broken, skip);
		Assert.Contains(missing, skip);
		using var db = _fixture.CreateContext();
		Assert.Null(db.BlobMetadata.Single(b => b.Id == broken).Width);
		Assert.Equal(5, db.BlobMetadata.Single(b => b.Id == good).Width);
	}

	[Fact]
	public async Task SkippedAndAlreadyFilledAndNonImageRowsAreNotTouched()
	{
		var skipped = Add("2024/05/02/s.png");
		Add("2024/05/02/done.png", width: 7);
		Add("2024/05/02/doc.pdf", BlobKind.File);

		var processed = await RunAsync(new HashSet<Guid> { skipped });

		Assert.Equal(0, processed);
		_storage.Verify(s => s.OpenReadAsync(It.IsAny<BlobKind>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
	}

	[Fact]
	public async Task RespectsBatchSizeAndANextRunFinishesTheJob()
	{
		for (var i = 0; i < 3; i++)
		{
			Add($"2024/05/02/{i}.png");
			Serve($"original/2024/05/02/{i}.png", Png(3, 3));
		}

		Assert.Equal(2, await RunAsync(batchSize: 2));
		Assert.Equal(1, await RunAsync(batchSize: 2));
		Assert.Equal(0, await RunAsync(batchSize: 2));
	}

	public void Dispose() => _fixture.Dispose();
}
