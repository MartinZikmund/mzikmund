using MediatR;
using MZikmund.DataContracts.Stats;

namespace MZikmund.Web.Core.Features.Stats;

/// <summary>
/// Dashboard numbers for the inclusive range of UTC days <paramref name="From"/> to <paramref name="To"/>.
/// </summary>
public record GetSiteStatsQuery(DateOnly From, DateOnly To) : IRequest<SiteStatsDto>;
