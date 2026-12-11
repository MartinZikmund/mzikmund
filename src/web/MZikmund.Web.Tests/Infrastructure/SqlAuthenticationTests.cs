using Microsoft.Data.SqlClient;

namespace MZikmund.Web.Tests.Infrastructure;

public class SqlAuthenticationTests
{
	// Production connects to Azure SQL with "Authentication=Active Directory Default".
	[Fact]
	public void ActiveDirectoryDefaultProviderIsAvailable()
	{
		var provider = SqlAuthenticationProvider.GetProvider(SqlAuthenticationMethod.ActiveDirectoryDefault);

		Assert.NotNull(provider);
	}
}
