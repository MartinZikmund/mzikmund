namespace MZikmund.Web.Core.Services;

public readonly record struct ImageDimensions(int Width, int Height);

public interface IImageDimensionProvider
{
	/// <summary>
	/// Looks up the pixel size of each image URL we host. URLs we know nothing about are left out of the result.
	/// </summary>
	Task<IReadOnlyDictionary<string, ImageDimensions>> GetAsync(IReadOnlyCollection<string> imageUrls, CancellationToken cancellationToken = default);
}
