using System.Net;
using Microsoft.AspNetCore.Http;
using MZikmund.Web.Infrastructure;

namespace MZikmund.Web.Tests.Infrastructure;

public class ViewerIpTests
{
	private static DefaultHttpContext Context(string? remoteIp, string? frontDoorIp = null)
	{
		DefaultHttpContext context = new();
		context.Connection.RemoteIpAddress = remoteIp is null ? null : IPAddress.Parse(remoteIp);
		if (frontDoorIp is not null)
		{
			context.Request.Headers[ViewerIp.AzureClientIpHeader] = frontDoorIp;
		}

		return context;
	}

	[Fact]
	public void FrontDoorHeader_Wins() =>
		Assert.Equal("203.0.113.7", ViewerIp.Resolve(Context("10.0.0.1", "203.0.113.7")));

	[Fact]
	public void WithoutTheHeader_UsesTheConnection() =>
		Assert.Equal("10.0.0.1", ViewerIp.Resolve(Context("10.0.0.1")));

	[Theory]
	[InlineData("")]
	[InlineData("not-an-ip")]
	[InlineData("203.0.113.7, 10.0.0.1")]
	public void MalformedHeader_IsIgnored(string header) =>
		Assert.Equal("10.0.0.1", ViewerIp.Resolve(Context("10.0.0.1", header)));

	[Fact]
	public void Ipv6_IsKept() =>
		Assert.Equal("2001:db8::1", ViewerIp.Resolve(Context("10.0.0.1", "2001:db8::1")));

	[Fact]
	public void NoAddressAtAll_ReturnsNull() =>
		Assert.Null(ViewerIp.Resolve(Context(null)));
}
