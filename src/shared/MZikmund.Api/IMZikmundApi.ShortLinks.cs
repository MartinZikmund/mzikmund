using MZikmund.DataContracts.ShortLinks;
using Refit;

namespace MZikmund.Api.Client;

public partial interface IMZikmundApi
{
	[Get("/v1/admin/shortlinks")]
	[Headers("Authorization: Bearer")]
	Task<ApiResponse<ShortLink[]>> GetShortLinksAsync();

	[Post("/v1/admin/shortlinks")]
	[Headers("Authorization: Bearer")]
	Task<ApiResponse<ShortLink>> AddShortLinkAsync([Body] ShortLink shortLink);

	[Put("/v1/admin/shortlinks/{linkId}")]
	[Headers("Authorization: Bearer")]
	Task<ApiResponse<ShortLink>> UpdateShortLinkAsync(Guid linkId, [Body] ShortLink shortLink);

	[Delete("/v1/admin/shortlinks/{linkId}")]
	[Headers("Authorization: Bearer")]
	Task<IApiResponse> DeleteShortLinkAsync(Guid linkId); // 204 No Content: a typed response would fail to deserialize the empty body

	/// <summary>Gets the post's short link, creating it on first use.</summary>
	[Put("/v1/admin/shortlinks/posts/{postId}")]
	[Headers("Authorization: Bearer")]
	Task<ApiResponse<ShortLink>> EnsurePostShortLinkAsync(Guid postId);
}
