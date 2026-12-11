using Launcher = Windows.System.Launcher;

namespace MZikmund.Services.Launching;

public sealed class LauncherService : ILauncherService
{
	public async Task<bool> LaunchAsync(Uri uri) => await Launcher.LaunchUriAsync(uri);
}
