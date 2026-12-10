namespace MZikmund.Web.Core.Features.Search;

public interface ISearchIndexProvider
{
	/// <summary>
	/// The current index. Waits for the first build, which starts with the app.
	/// </summary>
	ValueTask<SearchIndex> GetAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Asks for a rebuild in the background; returns at once.
	/// </summary>
	void RequestRebuild();
}
