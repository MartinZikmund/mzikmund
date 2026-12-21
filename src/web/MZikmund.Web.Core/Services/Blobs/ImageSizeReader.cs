using ImageMagick;

namespace MZikmund.Web.Core.Services.Blobs;

public static class ImageSizeReader
{
	/// <summary>
	/// Reads the displayed size from the image header, without decoding pixels.
	/// Browsers apply EXIF orientation, so sideways photos report swapped sides.
	/// </summary>
	public static (int Width, int Height) Read(Stream stream)
	{
		using MagickImage info = new();
		info.Ping(stream);
		var width = (int)info.Width;
		var height = (int)info.Height;
		var sideways = info.Orientation is Orientation.LeftTop or Orientation.RightTop
			or Orientation.RightBottom or Orientation.LeftBottom;
		return sideways ? (height, width) : (width, height);
	}
}
