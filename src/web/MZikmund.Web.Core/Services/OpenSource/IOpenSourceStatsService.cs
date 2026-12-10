namespace MZikmund.Web.Core.Services.OpenSource;

public interface IOpenSourceStatsService
{
	/// <summary>
	/// Never throws for API failures: falls back to the last good or the curated numbers.
	/// </summary>
	Task<OpenSourceStats> GetStatsAsync(CancellationToken cancellationToken = default);
}
