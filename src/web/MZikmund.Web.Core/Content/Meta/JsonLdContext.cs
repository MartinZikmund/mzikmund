using System.Text.Json.Nodes;

namespace MZikmund.Web.Core.Content.Meta;

/// <summary>
/// Per-request collection of page-specific JSON-LD documents, rendered by the head partial.
/// </summary>
public class JsonLdContext
{
	public List<JsonNode> Documents { get; } = new();

	public DateTimeOffset? ArticlePublished { get; set; }

	public DateTimeOffset? ArticleModified { get; set; }

	public void Add(JsonNode document) => Documents.Add(document);
}
