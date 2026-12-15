using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Core.Features.ShortLinks;
using MZikmund.Web.Filters;

namespace MZikmund.Web.Controllers.Admin;

/// <summary>
/// Represents admin operations for short links.
/// </summary>
[ApiController]
[Authorize(Policy = "AdminPolicy")]
[ShortLinksExceptionFilter]
[Route("api/v1/admin/shortlinks")]
public class ShortLinksAdminController : Controller
{
	private readonly IMediator _mediator;

	/// <summary>
	/// Initializes a new instance of the <see cref="ShortLinksAdminController"/> class.
	/// </summary>
	/// <param name="mediator">Mediator.</param>
	public ShortLinksAdminController(IMediator mediator) =>
		_mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));

	/// <summary>
	/// Gets all short links, newest first.
	/// </summary>
	[HttpGet]
	[Route("")]
	public async Task<IActionResult> GetAll() =>
		Ok(await _mediator.Send(new GetShortLinksQuery()));

	/// <summary>
	/// Creates a short link to a fixed URL. An empty slug gets a random one.
	/// </summary>
	/// <param name="newLink">Short link to create.</param>
	[HttpPost]
	[Route("")]
	public async Task<IActionResult> Add([FromBody] ShortLink newLink) =>
		Ok(await _mediator.Send(new CreateShortLinkCommand(newLink)));

	/// <summary>
	/// Updates a short link.
	/// </summary>
	/// <param name="linkId">Short link ID.</param>
	/// <param name="updatedLink">Short link.</param>
	[HttpPut]
	[Route("{linkId}")]
	public async Task<IActionResult> Update(Guid linkId, [FromBody] ShortLink updatedLink) =>
		Ok(await _mediator.Send(new UpdateShortLinkCommand(linkId, updatedLink)));

	/// <summary>
	/// Deletes a short link.
	/// </summary>
	/// <param name="linkId">Short link ID.</param>
	[HttpDelete]
	[Route("{linkId}")]
	public async Task<IActionResult> Delete(Guid linkId)
	{
		await _mediator.Send(new DeleteShortLinkCommand(linkId));
		return NoContent();
	}

	/// <summary>
	/// Gets the short link of a post, creating it on first use.
	/// </summary>
	/// <param name="postId">Post ID.</param>
	[HttpPut]
	[Route("posts/{postId}")]
	public async Task<IActionResult> EnsureForPost(Guid postId) =>
		Ok(await _mediator.Send(new EnsurePostShortLinkCommand(postId)));
}
