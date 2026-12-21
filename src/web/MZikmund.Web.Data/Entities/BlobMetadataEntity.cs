namespace MZikmund.Web.Data.Entities;

public class BlobMetadataEntity
{
	public Guid Id { get; set; }

	public BlobKind Kind { get; set; }

	public string BlobPath { get; set; } = "";

	public string FileName { get; set; } = "";

	public DateTimeOffset LastModified { get; set; }

	public long Size { get; set; }

	public string? ContentType { get; set; }

	/// <summary>Pixel size of the original image. Null until known (non-images, or not yet backfilled).</summary>
	public int? Width { get; set; }

	public int? Height { get; set; }
}

public enum BlobKind
{
	Image = 0,
	File = 1
}
