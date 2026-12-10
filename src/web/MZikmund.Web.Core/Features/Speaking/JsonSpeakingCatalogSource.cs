using System.Text.Json;
using System.Text.Json.Serialization;

namespace MZikmund.Web.Core.Features.Speaking;

/// <summary>Reads the talks from the speaking.json file embedded in this assembly.</summary>
public sealed class JsonSpeakingCatalogSource : ISpeakingCatalogSource
{
	public const string ResourceName = "MZikmund.Web.Core.Content.Speaking.speaking.json";

	private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
	{
		ReadCommentHandling = JsonCommentHandling.Skip,
		AllowTrailingCommas = true,
		UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
	};

	private readonly Lazy<SpeakingCatalog> _catalog = new(LoadEmbedded);

	public Task<SpeakingCatalog> GetCatalogAsync(CancellationToken cancellationToken = default) =>
		Task.FromResult(_catalog.Value);

	public static SpeakingCatalog Parse(Stream json)
	{
		SpeakingCatalog? catalog;
		try
		{
			catalog = JsonSerializer.Deserialize<SpeakingCatalog>(json, SerializerOptions);
		}
		catch (JsonException ex)
		{
			throw new InvalidDataException($"The speaking catalog is not valid JSON: {ex.Message}", ex);
		}

		catalog ??= SpeakingCatalog.Empty;
		Validate(catalog);
		return catalog;
	}

	private static SpeakingCatalog LoadEmbedded()
	{
		using var stream = typeof(JsonSpeakingCatalogSource).Assembly.GetManifestResourceStream(ResourceName)
			?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' is missing.");
		return Parse(stream);
	}

	private static void Validate(SpeakingCatalog catalog)
	{
		foreach (var talk in catalog.Talks)
		{
			var label = $"Talk '{talk.Title}' at '{talk.Event}' on {talk.Date}";
			if (string.IsNullOrWhiteSpace(talk.Event))
			{
				throw new InvalidDataException($"{label} needs an event.");
			}

			if (talk.Title is not null && string.IsNullOrWhiteSpace(talk.Title))
			{
				throw new InvalidDataException($"{label} has a blank title. Leave it out if the session is unknown.");
			}

			foreach (var url in new[] { talk.EventUrl, talk.SlidesUrl, talk.RecordingUrl, talk.CodeUrl })
			{
				if (url is not null && !IsWebUrl(url))
				{
					throw new InvalidDataException($"{label} has an invalid link '{url}'.");
				}
			}
		}

		foreach (var session in catalog.Sessions)
		{
			if (string.IsNullOrWhiteSpace(session.Title))
			{
				throw new InvalidDataException("Every offered session needs a title.");
			}
		}
	}

	private static bool IsWebUrl(string url) =>
		Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
