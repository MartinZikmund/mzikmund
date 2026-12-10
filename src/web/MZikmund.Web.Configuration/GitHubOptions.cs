namespace MZikmund.Web.Configuration;

/// <summary>
/// GitHub API access for the open-source stats. Loaded from the [GitHub] section.
/// </summary>
public class GitHubOptions
{
	/// <summary>
	/// Optional token that lifts the unauthenticated rate limit. It needs no scopes.
	/// Never committed - user secrets locally, App Service configuration in Azure.
	/// </summary>
	public string Token { get; set; } = "";
}
