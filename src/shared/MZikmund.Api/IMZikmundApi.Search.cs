using MZikmund.DataContracts.Search;
using Refit;

namespace MZikmund.Api.Client;

public partial interface IMZikmundApi
{
	[Get("/v1/search")]
	Task<ApiResponse<SearchResponse>> SearchAsync(
		[AliasAs("q")] string query,
		[AliasAs("limit")] int? limit = null,
		[AliasAs("offset")] int? offset = null);
}
