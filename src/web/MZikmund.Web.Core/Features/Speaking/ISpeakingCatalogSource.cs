namespace MZikmund.Web.Core.Features.Speaking;

/// <summary>Where talks come from. Today a reviewed JSON file in the repo; the database later, perhaps.</summary>
public interface ISpeakingCatalogSource
{
	Task<SpeakingCatalog> GetCatalogAsync(CancellationToken cancellationToken = default);
}
