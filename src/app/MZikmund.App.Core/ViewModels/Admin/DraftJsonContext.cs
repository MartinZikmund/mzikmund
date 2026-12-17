using System.Text.Json.Serialization;
using MZikmund.DataContracts.Blog;

namespace MZikmund.ViewModels.Admin;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Post))]
internal sealed partial class DraftJsonContext : JsonSerializerContext
{
}
