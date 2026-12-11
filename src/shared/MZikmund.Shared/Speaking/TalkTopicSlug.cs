using System.Text;

namespace MZikmund.Shared.Speaking;

public static class TalkTopicSlug
{
	/// <summary>
	/// URL-friendly topic key: ".NET" becomes "dotnet", "C#" becomes "csharp".
	/// </summary>
	public static string From(string topic)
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
