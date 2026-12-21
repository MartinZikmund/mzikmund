using MZikmund.DataContracts.Stats;
using Refit;

namespace MZikmund.Api.Client;

public partial interface IMZikmundApi
{
	/// <summary>Dashboard stats for an inclusive range of UTC days.</summary>
	[Get("/v1/admin/stats")]
	[Headers("Authorization: Bearer")]
	Task<ApiResponse<SiteStatsDto>> GetSiteStatsAsync(
		[Query(Format = "yyyy-MM-dd")] DateOnly from,
		[Query(Format = "yyyy-MM-dd")] DateOnly to);
}
