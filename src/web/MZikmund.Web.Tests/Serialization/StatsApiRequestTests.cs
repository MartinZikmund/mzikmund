using System.Globalization;
using System.Net;
using MZikmund.Api.Client;
using Refit;

namespace MZikmund.Web.Tests.Serialization;

public class StatsApiRequestTests
{
	[Fact]
	public async Task GetSiteStatsAsync_SendsIsoDates_WhateverTheCulture()
	{
		CapturingHandler handler = new();
		var api = RestService.ForGenerated<IMZikmundApi>(
			new HttpClient(handler) { BaseAddress = new Uri("https://example.test/api") });
		var culture = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
		try
		{
			await api.GetSiteStatsAsync(new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 21));
		}
		finally
		{
			CultureInfo.CurrentCulture = culture;
		}

		Assert.Equal("/api/v1/admin/stats", handler.Uri!.AbsolutePath);
		Assert.Equal("?from=2026-12-15&to=2026-12-21", handler.Uri.Query);
	}

	private sealed class CapturingHandler : HttpMessageHandler
	{
		public Uri? Uri { get; private set; }

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			Uri = request.RequestUri;
			return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request });
		}
	}
}
