namespace MZikmund.Web.Data.Entities;

/// <summary>
/// Anonymous read counts of one post on one UTC day from one source. Holds no personal data.
/// </summary>
public class PostViewDailyEntity
{
	public Guid PostId { get; set; }

	public DateOnly Date { get; set; }

	public PostViewSource Source { get; set; }

	public int Views { get; set; }

	/// <summary>Distinct readers that day, deduplicated in memory only.</summary>
	public int Visitors { get; set; }

	public virtual PostEntity Post { get; set; } = null!;
}
