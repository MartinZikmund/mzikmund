namespace MZikmund.Services.Launching;

/// <summary>
/// Opens links outside the app, in the browser or the app registered for them.
/// </summary>
public interface ILauncherService
{
	Task<bool> LaunchAsync(Uri uri);
}
