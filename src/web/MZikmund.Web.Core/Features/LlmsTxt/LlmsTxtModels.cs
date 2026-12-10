namespace MZikmund.Web.Core.Features.LlmsTxt;

public record LlmsPost(string RouteName, string Title, string? Abstract, DateTimeOffset? PublishedDate);

public record LlmsCategory(string RouteName, string DisplayName, int PostCount);

public record LlmsTxtData(IReadOnlyList<LlmsPost> Posts, IReadOnlyList<LlmsCategory> Categories);
