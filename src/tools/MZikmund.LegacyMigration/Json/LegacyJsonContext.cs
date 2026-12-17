using System.Text.Json.Serialization;

namespace MZikmund.LegacyMigration.Json;

[JsonSourceGenerationOptions(
	PropertyNameCaseInsensitive = true,
	NumberHandling = JsonNumberHandling.AllowReadingFromString)]
[JsonSerializable(typeof(IList<Post>))]
[JsonSerializable(typeof(IList<PostMeta>))]
[JsonSerializable(typeof(IList<Term>))]
[JsonSerializable(typeof(IList<TermRelationship>))]
[JsonSerializable(typeof(IList<TermTaxonomy>))]
internal sealed partial class LegacyJsonContext : JsonSerializerContext
{
}
