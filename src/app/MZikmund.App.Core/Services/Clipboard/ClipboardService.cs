using Windows.ApplicationModel.DataTransfer;
using SystemClipboard = Windows.ApplicationModel.DataTransfer.Clipboard;

namespace MZikmund.Services.Clipboard;

public sealed class ClipboardService : IClipboardService
{
	public void CopyText(string text)
	{
		DataPackage dataPackage = new();
		dataPackage.SetText(text);
		SystemClipboard.SetContent(dataPackage);
	}
}
