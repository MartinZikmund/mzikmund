using System.Text.Json;
using MZikmund.Api.Serialization;
using MZikmund.DataContracts.Stats;

namespace MZikmund.Web.Tests.Serialization;

public class SiteStatsSerializationTests
{
	[Fact]
	public void SiteStats_RoundTripsThroughTheApiContext()
	{
		SiteStatsDto stats = new()
		{
			From = new(2026, 12, 15),
			To = new(2026, 12, 21),
			Total = new(14, 8),
			Web = new(11, 6),
			App = new(3, 2),
			Daily = [new(new(2026, 12, 21), 4, 2)],
			TopPosts = [new(Guid.NewGuid(), "Hello", "hello", 7, 4)],
			CommentCount = 2,
			PublishingCalendar = [new(2026, 12, 3)],
		};

		var json = JsonSerializer.Serialize(stats, MZikmundApiSerializerContext.Default.SiteStatsDto);
		var copy = JsonSerializer.Deserialize(json, MZikmundApiSerializerContext.Default.SiteStatsDto)!;

		Assert.Contains("\"from\":\"2026-12-15\"", json, StringComparison.Ordinal);
		Assert.Equal((stats.From, stats.To, stats.Total, stats.Web, stats.App, stats.CommentCount), (copy.From, copy.To, copy.Total, copy.Web, copy.App, copy.CommentCount));
		Assert.Equal(stats.Daily, copy.Daily);
		Assert.Equal(stats.TopPosts, copy.TopPosts);
		Assert.Equal(stats.PublishingCalendar, copy.PublishingCalendar);
	}
}
