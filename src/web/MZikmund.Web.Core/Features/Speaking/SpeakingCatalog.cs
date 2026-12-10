namespace MZikmund.Web.Core.Features.Speaking;

public sealed record SpeakingCatalog
{
	public static SpeakingCatalog Empty { get; } = new();

	public IReadOnlyList<Talk> Talks { get; init; } = [];

	public IReadOnlyList<SpeakingSession> Sessions { get; init; } = [];
}
