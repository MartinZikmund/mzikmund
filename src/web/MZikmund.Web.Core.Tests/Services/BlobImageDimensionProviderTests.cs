using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MZikmund.Web.Core.Services;
using MZikmund.Web.Core.Services.Blobs;
using MZikmund.Web.Core.Tests.Infrastructure;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Tests.Services;

public sealed class BlobImageDimensionProviderTests : IDisposable
{
	private const string Cdn = "https://cdn.test/media/";

	private readonly CommentsDbFixture _fixture = new();
	private readonly BlobImageDimensionProvider _provider;

	public BlobImageDimensionProviderTests()
	{
		Mock<IBlobUrlProvider> urls = new();
		urls.Setup(u => u.GetUrl(BlobKind.Image, It.IsAny<string>())).Returns((BlobKind _, string p) => new Uri(Cdn + p));

		ServiceCollection services = new();
		services.AddScoped(_ => _fixture.CreateContext());
		var scopeFactory = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();

		_provider = new BlobImageDimensionProvider(scopeFactory, urls.Object, new Cache(new MemoryCache(new MemoryCacheOptions())));

		using var db = _fixture.CreateContext();
		db.BlobMetadata.Add(new BlobMetadataEntity { Id = Guid.NewGuid(), Kind = BlobKind.Image, BlobPath = "2024/05/02/a.png", FileName = "a.png", Width = 2000, Height = 1000 });
		db.BlobMetadata.Add(new BlobMetadataEntity { Id = Guid.NewGuid(), Kind = BlobKind.Image, BlobPath = "2024/05/02/no-dims.png", FileName = "no-dims.png" });
		db.BlobMetadata.Add(new BlobMetadataEntity { Id = Guid.NewGuid(), Kind = BlobKind.Image, BlobPath = "resized/2024/05/03/v-800.png", FileName = "v-800.png", Width = 800, Height = 400 });
		db.SaveChanges();
	}

	[Fact]
	public async Task OriginalMapsToLogicalImage()
	{
		var url = Cdn + "original/2024/05/02/a.png";

		var result = await _provider.GetAsync(new[] { url });

		Assert.Equal(new ImageDimensions(2000, 1000), result[url]);
	}

	[Fact]
	public async Task ResizedVariantKeepsAspectRatio()
	{
		var url = Cdn + "resized/2024/05/02/a-800.png";

		var result = await _provider.GetAsync(new[] { url });

		Assert.Equal(new ImageDimensions(800, 400), result[url]);
	}

	[Fact]
	public async Task ThumbnailKeepsAspectRatio()
	{
		var url = Cdn + "thumbnail/2024/05/02/a.png";

		var result = await _provider.GetAsync(new[] { url });

		Assert.Equal(new ImageDimensions(200, 100), result[url]);
	}

	[Fact]
	public async Task VariantRowsStoredByTheOldSyncAreMatchedExactly()
	{
		var url = Cdn + "resized/2024/05/03/v-800.png";

		var result = await _provider.GetAsync(new[] { url });

		Assert.Equal(new ImageDimensions(800, 400), result[url]);
	}

	[Fact]
	public async Task QueryStringAndEscapingAreIgnored()
	{
		var url = Cdn + "original/2024/05/02/a.png?v=3";

		var result = await _provider.GetAsync(new[] { url });

		Assert.Equal(2000, result[url].Width);
	}

	[Fact]
	public async Task ExternalMissingAndUndimensionedImagesAreLeftOut()
	{
		var urls = new[]
		{
			"https://elsewhere.test/media/original/2024/05/02/a.png",
			Cdn + "original/2024/05/02/missing.png",
			Cdn + "original/2024/05/02/no-dims.png",
			"not a url",
		};

		var result = await _provider.GetAsync(urls);

		Assert.Empty(result);
	}

	public void Dispose() => _fixture.Dispose();
}
