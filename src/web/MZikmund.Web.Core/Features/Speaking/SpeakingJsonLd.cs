using System.Globalization;
using System.Text.Json.Nodes;

namespace MZikmund.Web.Core.Features.Speaking;

/// <summary>schema.org Event markup for upcoming talks, so search engines can list them.</summary>
public static class SpeakingJsonLd
{
	/// <returns>The JSON-LD document, or null when there is nothing upcoming to describe.</returns>
	public static string? BuildUpcomingEvents(IReadOnlyList<Talk> upcoming, string pageUrl, string speakerName, string speakerUrl)
	{
		if (upcoming.Count == 0)
		{
			return null;
		}

		JsonArray events = new();
		foreach (var talk in upcoming)
		{
			JsonObject item = new()
			{
				["@type"] = "Event",
				["name"] = talk.DisplayTitle,
				["startDate"] = talk.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
				["eventStatus"] = "https://schema.org/EventScheduled",
				["eventAttendanceMode"] = talk.IsOnline
					? "https://schema.org/OnlineEventAttendanceMode"
					: "https://schema.org/OfflineEventAttendanceMode",
				["location"] = BuildLocation(talk, pageUrl),
				["performer"] = new JsonObject
				{
					["@type"] = "Person",
					["name"] = speakerName,
					["url"] = speakerUrl,
				},
				["superEvent"] = new JsonObject
				{
					["@type"] = "Event",
					["name"] = talk.Event,
				},
				["url"] = talk.EventUrl ?? pageUrl,
			};

			if (!string.IsNullOrWhiteSpace(talk.Abstract))
			{
				item["description"] = talk.Abstract;
			}

			events.Add(item);
		}

		JsonObject document = new()
		{
			["@context"] = "https://schema.org",
			["@graph"] = events,
		};

		// The default encoder escapes <, > and &, so the output is safe inside a <script> element.
		return document.ToJsonString();
	}

	private static JsonObject BuildLocation(Talk talk, string pageUrl)
	{
		if (talk.IsOnline)
		{
			return new()
			{
				["@type"] = "VirtualLocation",
				["url"] = talk.EventUrl ?? pageUrl,
			};
		}

		JsonObject address = new() { ["@type"] = "PostalAddress" };
		if (!string.IsNullOrWhiteSpace(talk.City))
		{
			address["addressLocality"] = talk.City;
		}

		if (!string.IsNullOrWhiteSpace(talk.Country))
		{
			address["addressCountry"] = talk.Country;
		}

		return new()
		{
			["@type"] = "Place",
			["name"] = talk.Event,
			["address"] = address,
		};
	}
}
