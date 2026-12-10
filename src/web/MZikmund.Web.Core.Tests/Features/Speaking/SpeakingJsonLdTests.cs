using System.Text.Json;
using MZikmund.Web.Core.Features.Speaking;

namespace MZikmund.Web.Core.Tests.Features.Speaking;

public class SpeakingJsonLdTests
{
	private const string PageUrl = "https://mzikmund.dev/speaking";

	[Fact]
	public void BuildUpcomingEvents_NothingUpcoming_ReturnsNull() =>
		Assert.Null(SpeakingJsonLd.BuildUpcomingEvents([], PageUrl, "Martin Zikmund", "https://mzikmund.dev"));

	[Fact]
	public void BuildUpcomingEvents_InPerson_DescribesEventAndPlace()
	{
		Talk talk = new()
		{
			Title = "Forging DOOM",
			Event = "Example Conf 2027",
			EventUrl = "https://example.com/",
			City = "Oslo",
			Country = "Norway",
			Date = new(2027, 1, 20),
			Abstract = "Engineering tricks.",
		};

		using var document = JsonDocument.Parse(SpeakingJsonLd.BuildUpcomingEvents([talk], PageUrl, "Martin Zikmund", "https://mzikmund.dev")!);

		var root = document.RootElement;
		Assert.Equal("https://schema.org", root.GetProperty("@context").GetString());
		var item = Assert.Single(root.GetProperty("@graph").EnumerateArray());
		Assert.Equal("Event", item.GetProperty("@type").GetString());
		Assert.Equal("Forging DOOM", item.GetProperty("name").GetString());
		Assert.Equal("2027-01-20", item.GetProperty("startDate").GetString());
		Assert.Equal("https://schema.org/OfflineEventAttendanceMode", item.GetProperty("eventAttendanceMode").GetString());
		Assert.Equal("Place", item.GetProperty("location").GetProperty("@type").GetString());
		Assert.Equal("Oslo", item.GetProperty("location").GetProperty("address").GetProperty("addressLocality").GetString());
		Assert.Equal("Martin Zikmund", item.GetProperty("performer").GetProperty("name").GetString());
		Assert.Equal("https://example.com/", item.GetProperty("url").GetString());
		Assert.Equal("Engineering tricks.", item.GetProperty("description").GetString());
	}

	[Fact]
	public void BuildUpcomingEvents_Online_UsesVirtualLocationAndFallsBackToPageUrl()
	{
		Talk talk = new() { Title = "T", Event = "E", Date = new(2027, 1, 20), IsOnline = true };

		using var document = JsonDocument.Parse(SpeakingJsonLd.BuildUpcomingEvents([talk], PageUrl, "Martin Zikmund", "https://mzikmund.dev")!);

		var item = document.RootElement.GetProperty("@graph")[0];
		Assert.Equal("https://schema.org/OnlineEventAttendanceMode", item.GetProperty("eventAttendanceMode").GetString());
		Assert.Equal("VirtualLocation", item.GetProperty("location").GetProperty("@type").GetString());
		Assert.Equal(PageUrl, item.GetProperty("url").GetString());
		Assert.False(item.TryGetProperty("description", out _));
	}

	[Fact]
	public void BuildUpcomingEvents_EscapesMarkupSoItCannotCloseTheScriptElement()
	{
		Talk talk = new() { Title = "</script><script>alert(1)</script>", Event = "E", Date = new(2027, 1, 20) };

		var json = SpeakingJsonLd.BuildUpcomingEvents([talk], PageUrl, "Martin Zikmund", "https://mzikmund.dev")!;

		Assert.DoesNotContain("</script>", json, StringComparison.OrdinalIgnoreCase);
	}
}
