using Moq;
using MZikmund.Web.Core.Features.Images;
using MZikmund.Web.Core.Services.Blobs;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Tests.Features;

public class UploadImageHandlerTests
{
	[Fact]
	public async Task StoresTheOriginalDimensions()
	{
		using CommentsDbFixture fixture = new();
		Mock<IBlobStorage> storage = new();
		storage.Setup(s => s.AddAsync(BlobKind.Image, It.IsAny<string>(), It.IsAny<Stream>()))
			.ReturnsAsync((BlobKind _, string path, Stream _) => new BlobStorageItem(path, DateTimeOffset.UtcNow, 1));
		Mock<IBlobPathGenerator> paths = new();
		paths.Setup(p => p.GenerateBlobPath(It.IsAny<string>())).Returns("2024/05/02/pic.png");
		Mock<IBlobUrlProvider> urls = new();
		urls.Setup(u => u.GetUrl(It.IsAny<BlobKind>(), It.IsAny<string>())).Returns(new Uri("https://cdn.test/x"));
		using var db = fixture.CreateContext();
		UploadImageHandler handler = new(storage.Object, paths.Object, urls.Object, db);
		using MemoryStream stream = new(ImageDimensionBackfillTests.Png(1500, 700));

		await handler.Handle(new UploadImageCommand("pic.png", stream), CancellationToken.None);

		var row = Assert.Single(db.BlobMetadata);
		Assert.Equal(1500, row.Width);
		Assert.Equal(700, row.Height);
	}
}
