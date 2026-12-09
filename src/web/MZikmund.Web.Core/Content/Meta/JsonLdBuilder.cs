using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using MZikmund.DataContracts.Blog;
using MZikmund.DataContracts.Videos;

namespace MZikmund.Web.Core.Content.Meta;

/// <summary>
/// Builds schema.org JSON-LD documents. Output goes through System.Text.Json, never string concatenation.
/// </summary>
public static class JsonLdBuilder
{
	public const string PersonName = "Martin Zikmund";

	private static readonly JsonSerializerOptions _serializerOptions = new()
	{
		// The default encoder escapes < > & ', so "</script>" in a value cannot end the block.
		Encoder = JavaScriptEncoder.Default,
	};

	public static string PersonId(string baseUrl) => baseUrl + "/#person";

	public static string WebSiteId(string baseUrl) => baseUrl + "/#website";

	public static string Serialize(JsonNode document) => document.ToJsonString(_serializerOptions);

	public static JsonObject Person(string baseUrl, IEnumerable<string> sameAs) => new()
	{
		["@context"] = "https://schema.org",
		["@type"] = "Person",
		["@id"] = PersonId(baseUrl),
		["name"] = PersonName,
		["url"] = baseUrl + "/",
		["image"] = baseUrl + "/img/martin-zikmund.jpg",
		["jobTitle"] = "Freelance .NET software engineer",
		["sameAs"] = new JsonArray(sameAs.Select(url => (JsonNode?)JsonValue.Create(url)).ToArray()),
	};

	public static JsonObject WebSite(string baseUrl) => new()
	{
		["@context"] = "https://schema.org",
		["@type"] = "WebSite",
		["@id"] = WebSiteId(baseUrl),
		["name"] = PersonName,
		["url"] = baseUrl + "/",
		["publisher"] = new JsonObject { ["@id"] = PersonId(baseUrl) },
	};

	public static JsonObject BlogPosting(string baseUrl, Post post, string? imageUrl)
	{
		var url = $"{baseUrl}/Blog/{post.RouteName}";
		var doc = new JsonObject
		{
			["@context"] = "https://schema.org",
			["@type"] = "BlogPosting",
			["@id"] = url + "#article",
			["headline"] = post.Title,
			["url"] = url,
			["mainEntityOfPage"] = new JsonObject { ["@type"] = "WebPage", ["@id"] = url },
			["author"] = new JsonObject { ["@id"] = PersonId(baseUrl) },
			["publisher"] = new JsonObject { ["@id"] = PersonId(baseUrl) },
			["inLanguage"] = post.LanguageCode,
		};

		if (!string.IsNullOrWhiteSpace(post.Abstract))
		{
			doc["description"] = post.Abstract;
		}

		if (!string.IsNullOrWhiteSpace(imageUrl))
		{
			doc["image"] = imageUrl;
		}

		if (post.PublishedDate is { } published)
		{
			doc["datePublished"] = Iso(published);
			doc["dateModified"] = Iso(post.LastModifiedDate ?? published);
		}

		if (post.Tags.Length > 0)
		{
			doc["keywords"] = string.Join(", ", post.Tags.Select(tag => tag.DisplayName));
		}

		return doc;
	}

	/// <param name="isFree">Only pass true when the page itself says the app is free.</param>
	public static JsonObject SoftwareApplication(
		string baseUrl,
		string name,
		string description,
		string pagePath,
		IEnumerable<string> operatingSystems,
		IEnumerable<string> storeUrls,
		string? iconUrl,
		bool isFree)
	{
		var doc = new JsonObject
		{
			["@context"] = "https://schema.org",
			["@type"] = "SoftwareApplication",
			["name"] = name,
			["description"] = description,
			["url"] = baseUrl + pagePath,
			["applicationCategory"] = "UtilitiesApplication",
			["operatingSystem"] = string.Join(", ", operatingSystems),
			["author"] = new JsonObject { ["@id"] = PersonId(baseUrl) },
		};

		var downloads = storeUrls.ToArray();
		if (downloads.Length > 0)
		{
			doc["downloadUrl"] = downloads[0];
		}

		if (!string.IsNullOrWhiteSpace(iconUrl))
		{
			doc["image"] = iconUrl;
		}

		if (isFree)
		{
			doc["offers"] = new JsonObject
			{
				["@type"] = "Offer",
				["price"] = "0",
				["priceCurrency"] = "USD",
			};
		}

		return doc;
	}

	public static JsonObject VideoList(IEnumerable<VideoDto> videos) => new()
	{
		["@context"] = "https://schema.org",
		["@type"] = "ItemList",
		["itemListElement"] = new JsonArray(videos
			.Select((video, index) => (JsonNode?)new JsonObject
			{
				["@type"] = "ListItem",
				["position"] = index + 1,
				["item"] = new JsonObject
				{
					["@type"] = "VideoObject",
					["name"] = video.Title,
					["description"] = video.Description,
					["thumbnailUrl"] = video.ThumbnailUrl,
					["uploadDate"] = Iso(video.PublishedDate),
					["contentUrl"] = video.YouTubeUrl,
					["embedUrl"] = $"https://www.youtube.com/embed/{Uri.EscapeDataString(video.VideoId)}",
				},
			})
			.ToArray()),
	};

	public static string Iso(DateTimeOffset date) =>
		date.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}
