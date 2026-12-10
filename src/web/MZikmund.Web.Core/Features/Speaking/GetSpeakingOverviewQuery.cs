using MediatR;

namespace MZikmund.Web.Core.Features.Speaking;

public sealed record GetSpeakingOverviewQuery(string? TopicSlug) : IRequest<SpeakingOverview>;
