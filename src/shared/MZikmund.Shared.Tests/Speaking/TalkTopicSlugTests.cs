using MZikmund.Shared.Speaking;

namespace MZikmund.Shared.Tests.Speaking;

public class TalkTopicSlugTests
{
	[Theory]
	[InlineData(".NET", "dotnet")]
	[InlineData("C#", "csharp")]
	[InlineData("Uno Platform", "uno-platform")]
	[InlineData("  Open source  ", "open-source")]
	[InlineData("AI & ML", "ai-ml")]
	public void From_MakesAUrlFriendlyKey(string topic, string expected) =>
		Assert.Equal(expected, TalkTopicSlug.From(topic));
}
