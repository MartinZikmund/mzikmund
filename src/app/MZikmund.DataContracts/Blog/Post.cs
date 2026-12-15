namespace MZikmund.DataContracts.Blog;

public class Post
{
	private string _content = "";

	public Guid Id { get; set; } = Guid.Empty;

	public string RouteName { get; set; } = "";

	public string Title { get; set; } = "";

	public string Content
	{
		get => _content.ReplaceLineEndings("\r\n");
		set => _content = value;
	}

	public string Abstract { get; set; } = "";

	public string? HeroImageUrl { get; set; }

	public string? HeroImageAlt { get; set; }

	public DateTimeOffset? PublishedDate { get; set; }

	public DateTimeOffset? LastModifiedDate { get; set; }

	public Category[] Categories { get; set; } = Array.Empty<Category>();

	public Tag[] Tags { get; set; } = Array.Empty<Tag>();

	public string LanguageCode { get; set; } = "en";

	public bool IsPublished { get; set; }

	/// <summary>
	/// Slug of the post's short link. When saving, empty leaves the link as it is;
	/// read back only through the admin endpoints.
	/// </summary>
	public string? ShortLinkSlug { get; set; }

	/// <summary>Full short URL, filled in by the server.</summary>
	public string? ShortLinkUrl { get; set; }

	/// <summary>Last edit date, or null unless it is more than a day after publishing.</summary>
	public DateTimeOffset? GetDisplayedUpdatedDate() =>
		PublishedDate.HasValue && LastModifiedDate.HasValue && LastModifiedDate.Value - PublishedDate.Value > TimeSpan.FromDays(1) ? LastModifiedDate : null;
}
