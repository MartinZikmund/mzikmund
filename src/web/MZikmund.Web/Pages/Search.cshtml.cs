using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using MZikmund.DataContracts.Search;
using MZikmund.Web.Core.Features.Search;

namespace MZikmund.Web.Pages;

public class SearchModel : PageModel
{
	public const int PageSize = 10;

	// Deep pages of a search are noise; ten of them is already a hundred results.
	private const int MaxPageNumber = 10;

	private readonly IMediator _mediator;

	public SearchModel(IMediator mediator) => _mediator = mediator;

	[BindProperty(SupportsGet = true, Name = "q")]
	public string? Query { get; set; }

	[BindProperty(SupportsGet = true)]
	public int PageNumber { get; set; } = 1;

	/// <summary>
	/// <c>null</c> until a query has been entered.
	/// </summary>
	public SearchResponse? Response { get; private set; }

	public int PageCount => Response is null
		? 0
		: Math.Min(MaxPageNumber, (int)Math.Ceiling(Response.TotalCount / (double)PageSize));

	public async Task OnGetAsync(CancellationToken cancellationToken)
	{
		Query = Query?.Trim();
		if (string.IsNullOrEmpty(Query))
		{
			return;
		}

		PageNumber = Math.Clamp(PageNumber, 1, MaxPageNumber);
		Response = await _mediator.Send(new SearchQuery(Query, (PageNumber - 1) * PageSize, PageSize), cancellationToken);
		Query = Response.Query;
	}

	public string PageUrl(int pageNumber)
	{
		Dictionary<string, string?> parameters = new() { ["q"] = Query };
		if (pageNumber > 1)
		{
			parameters["pageNumber"] = pageNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
		}

		return QueryHelpers.AddQueryString("/search", parameters);
	}
}
