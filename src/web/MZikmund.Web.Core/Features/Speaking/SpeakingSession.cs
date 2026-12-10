namespace MZikmund.Web.Core.Features.Speaking;

/// <summary>A session Martin offers to organisers, independent of any event.</summary>
public sealed record SpeakingSession
{
	public required string Title { get; init; }

	public string? Summary { get; init; }

	public bool IsWorkshop { get; init; }

	public IReadOnlyList<string> Topics { get; init; } = [];
}
