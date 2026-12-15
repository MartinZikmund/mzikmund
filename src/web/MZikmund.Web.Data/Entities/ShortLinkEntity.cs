namespace MZikmund.Web.Data.Entities;

public class ShortLinkEntity
{
	public Guid Id { get; set; }

	/// <summary>Lowercase path segment on the short domain.</summary>
	public string Slug { get; set; } = "";

	/// <summary>Absolute URL or a site-relative path. Null when the link follows a post.</summary>
	public string? TargetUrl { get; set; }

	/// <summary>Post the link follows; its URL is resolved on every click, so renames keep working.</summary>
	public Guid? PostId { get; set; }

	public virtual PostEntity? Post { get; set; }

	/// <summary>301 when true, 302 otherwise.</summary>
	public bool IsPermanent { get; set; }

	public long ClickCount { get; set; }

	public DateTime CreatedOn { get; set; }

	public DateTime? LastClickedOn { get; set; }
}
