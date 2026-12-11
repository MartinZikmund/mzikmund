using MZikmund.DataContracts.Apps;
using Refit;

namespace MZikmund.Api.Client;

public partial interface IMZikmundApi
{
	[Get("/v1/apps")]
	Task<ApiResponse<List<AppDto>>> GetAppsAsync();
}
