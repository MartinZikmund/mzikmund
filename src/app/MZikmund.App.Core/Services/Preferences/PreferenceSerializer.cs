using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MZikmund.Services.Preferences;

/// <summary>
/// Reads and writes complex preferences in the format the previous serializer (Json.NET) produced,
/// so values users saved earlier keep loading.
/// </summary>
internal static class PreferenceSerializer
{
	public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, GetTypeInfo<T>());

	public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize(json, GetTypeInfo<T>());

	private static JsonTypeInfo<T> GetTypeInfo<T>() =>
		(JsonTypeInfo<T>)PreferencesJsonContext.Default.Options.GetTypeInfo(typeof(T));
}

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(AppTheme))]
[JsonSerializable(typeof(DateTimeOffset))]
[JsonSerializable(typeof(DateTimeOffset?))]
internal sealed partial class PreferencesJsonContext : JsonSerializerContext
{
}
