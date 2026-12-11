using MZikmund.DataContracts.Speaking;
using Refit;

namespace MZikmund.Api.Client;

public partial interface IMZikmundApi
{
	[Get("/v1/speaking")]
	Task<ApiResponse<SpeakingDto>> GetSpeakingAsync();
}
