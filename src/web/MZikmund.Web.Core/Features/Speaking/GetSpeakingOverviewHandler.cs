using MediatR;
using MZikmund.Web.Core.Services;

namespace MZikmund.Web.Core.Features.Speaking;

public sealed class GetSpeakingOverviewHandler : IRequestHandler<GetSpeakingOverviewQuery, SpeakingOverview>
{
	private readonly ISpeakingCatalogSource _source;
	private readonly IDateProvider _dateProvider;

	public GetSpeakingOverviewHandler(ISpeakingCatalogSource source, IDateProvider dateProvider)
	{
		_source = source;
		_dateProvider = dateProvider;
	}

	public async Task<SpeakingOverview> Handle(GetSpeakingOverviewQuery request, CancellationToken cancellationToken)
	{
		var catalog = await _source.GetCatalogAsync(cancellationToken);
		var today = DateOnly.FromDateTime(_dateProvider.UtcNow.UtcDateTime);
		return SpeakingOverviewBuilder.Build(catalog, today, request.TopicSlug);
	}
}
