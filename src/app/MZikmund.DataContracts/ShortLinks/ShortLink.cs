namespace MZikmund.DataContracts.ShortLinks;

public class ShortLink
{
	public Guid Id { get; set; }

	public string Slug { get; set; } = "";

	/// <summary>Absolute URL or a site-relative path. Ignored when <see cref="PostId"/> is set.</summary>
	public string? TargetUrl { get; set; }

	/// <summary>Post the link follows instead of a fixed URL.</summary>
	public Guid? PostId { get; set; }

	public string? PostTitle { get; set; }

	/// <summary>301 when true, 302 otherwise.</summary>
	public bool IsPermanent { get; set; }

	public long ClickCount { get; set; }

	public DateTimeOffset CreatedDate { get; set; }

	public DateTimeOffset? LastClickedDate { get; set; }

	/// <summary>Full short URL, filled in by the server.</summary>
	public string ShortUrl { get; set; } = "";
}
