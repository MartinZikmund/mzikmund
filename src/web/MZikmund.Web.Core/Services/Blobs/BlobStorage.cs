using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Logging;
using MZikmund.DataContracts.Blobs;
using MZikmund.Web.Configuration;
using MZikmund.Web.Configuration.Connections;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Services.Blobs;

public class BlobStorage : IBlobStorage
{
	private readonly ILogger<BlobStorage> _logger;

	private readonly BlobContainerClient _mediaContainer;
	private readonly BlobContainerClient _filesContainer;

	private readonly FileExtensionContentTypeProvider _fileExtensionContentTypeProvider = new();

	public BlobStorage(
		ISiteConfiguration siteConfiguration,
		IConnectionStringProvider connectionStringProvider,
		ILogger<BlobStorage> logger)
	{
		_logger = logger;

		_mediaContainer = new(connectionStringProvider.AzureBlobStorage, siteConfiguration.BlobStorage.MediaContainerName);
		_filesContainer = new(connectionStringProvider.AzureBlobStorage, siteConfiguration.BlobStorage.FilesContainerName);
	}

	public async Task InitializeAsync()
	{
		await _mediaContainer.CreateIfNotExistsAsync();
		await _mediaContainer.SetAccessPolicyAsync(PublicAccessType.Blob);
		await _filesContainer.CreateIfNotExistsAsync();
		await _filesContainer.SetAccessPolicyAsync(PublicAccessType.Blob);
	}

	public async Task<BlobStorageItem> AddAsync(BlobKind blobKind, string blobPath, byte[] imageBytes)
	{
		await using var stream = new MemoryStream(imageBytes);
		return await AddAsync(blobKind, blobPath, stream);
	}

	public async Task<BlobStorageItem> AddAsync(BlobKind blobKind, string blobPath, Stream stream)
	{
		if (string.IsNullOrWhiteSpace(blobPath))
		{
			throw new ArgumentNullException(nameof(blobPath));
		}

		_logger.LogInformation($"Uploading {blobPath} to Azure Blob Storage.");

		var containerClient = GetBlobContainerClient(blobKind);
		var blobClient = containerClient.GetBlobClient(blobPath);
		var contentType = GetContentType(blobPath);
		var blobHttpHeader = new BlobHttpHeaders
		{
			ContentType = contentType
		};

		var uploadedBlob = await blobClient.UploadAsync(stream, blobHttpHeader);

		_logger.LogInformation($"Uploaded blob '{blobPath}' to Azure Blob Storage, ETag '{uploadedBlob.Value.ETag}'");
		var modified = uploadedBlob.Value.LastModified;

		// Get the blob properties to retrieve the size
		var properties = await blobClient.GetPropertiesAsync();
		var size = properties.Value.ContentLength;

		return new(blobPath, modified, size);
	}

	private string GetContentType(string path)
	{
		if (_fileExtensionContentTypeProvider.TryGetContentType(path, out var contentType))
		{
			return contentType;
		}

		return "application/octet-stream";
	}

	public async Task<Stream> OpenReadAsync(BlobKind blobKind, string blobPath, CancellationToken cancellationToken = default)
	{
		var blobClient = GetBlobContainerClient(blobKind).GetBlobClient(blobPath);
		MemoryStream stream = new();
		await blobClient.DownloadToAsync(stream, cancellationToken);
		stream.Position = 0;
		return stream;
	}

	public async Task DeleteAsync(BlobKind blobKind, string fileName)
	{
		var containerClient = GetBlobContainerClient(blobKind);
		await containerClient.DeleteBlobIfExistsAsync(fileName);
	}

	public async Task<BlobStorageItem[]> ListAsync(BlobKind blobKind, string? prefix = null)
	{
		var containerClient = GetBlobContainerClient(blobKind);
		var blobs = new List<BlobStorageItem>();
		await foreach (var blob in containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix, CancellationToken.None))
		{
			var blobName = blob.Name;
			var modified = blob.Properties.LastModified;
			var size = blob.Properties.ContentLength ?? 0;
			blobs.Add(new(blobName, modified, size));
		}

		return blobs.ToArray();
	}



	private BlobContainerClient GetBlobContainerClient(BlobKind blobKind)
	{
		var containerClient = blobKind switch
		{
			BlobKind.Image => _mediaContainer,
			BlobKind.File => _filesContainer,
			_ => throw new ArgumentOutOfRangeException(nameof(blobKind), blobKind, null)
		};

		return containerClient;
	}
}
