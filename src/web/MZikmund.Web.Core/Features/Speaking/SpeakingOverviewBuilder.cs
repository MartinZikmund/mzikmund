using System.Text;

namespace MZikmund.Web.Core.Features.Speaking;

public static class SpeakingOverviewBuilder
{
	/// <summary>
	/// Splits talks into upcoming (soonest first) and past (grouped by year, newest first).
	/// A talk happening <paramref name="today"/> still counts as upcoming.
	/// </summary>
	public static SpeakingOverview Build(SpeakingCatalog catalog, DateOnly today, string? topicSlug)
	{
		var topics = catalog.Talks
			.SelectMany(talk => talk.Topics.Distinct(StringComparer.OrdinalIgnoreCase))
			.GroupBy(ToSlug)
			.Select(group => new TalkTopic(group.First(), group.Key, group.Count()))
			.OrderByDescending(topic => topic.Count)
			.ThenBy(topic => topic.Name, StringComparer.OrdinalIgnoreCase)
			.ToArray();

		// An unknown slug (stale link, typo) shows everything rather than an empty page.
		var selected = string.IsNullOrWhiteSpace(topicSlug)
			? null
			: topics.FirstOrDefault(topic => topic.Slug.Equals(topicSlug.Trim(), StringComparison.OrdinalIgnoreCase));

		var upcoming = catalog.Talks
			.Where(talk => talk.Date >= today)
			.OrderBy(talk => talk.Date)
			.ThenBy(talk => talk.Event, StringComparer.OrdinalIgnoreCase)
			.ToArray();

		var past = catalog.Talks
			.Where(talk => talk.Date < today)
			.GroupBy(talk => talk.Date.Year)
			.OrderByDescending(group => group.Key)
			.Select(group => new TalkYear(
				group.Key,
				group.OrderByDescending(talk => talk.Date).ThenBy(talk => talk.Event, StringComparer.OrdinalIgnoreCase).ToArray()))
			.ToArray();

		return new(upcoming, past, topics, selected, catalog.Sessions);
	}

	/// <summary>URL-friendly topic key: ".NET" becomes "dotnet", "C#" becomes "csharp".</summary>
	public static string ToSlug(string topic)
	{
		var normalized = topic.Trim().ToLowerInvariant()
			.Replace("c#", "csharp", StringComparison.Ordinal)
			.Replace(".net", "dotnet", StringComparison.Ordinal);

		StringBuilder slug = new(normalized.Length);
		foreach (var character in normalized)
		{
			if (char.IsAsciiLetterOrDigit(character))
			{
				slug.Append(character);
			}
			else if (slug.Length > 0 && slug[^1] != '-')
			{
				slug.Append('-');
			}
		}

		return slug.ToString().TrimEnd('-');
	}
}
