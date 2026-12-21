using MZikmund.Web.Core.Features.Stats;
using static MZikmund.Web.Core.Tests.Features.Stats.StatsSeed;

namespace MZikmund.Web.Core.Tests.Features.Stats;

public class UniqueVisitorTrackerTests
{
	private static readonly Guid PostA = Guid.NewGuid();
	private static readonly Guid PostB = Guid.NewGuid();

	[Fact]
	public void FirstVisit_IsNew_RepeatIsNot()
	{
		UniqueVisitorTracker tracker = new();

		Assert.True(tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA));
		Assert.False(tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA));
	}

	[Fact]
	public void SameVisitor_OnAnotherPost_IsNew()
	{
		UniqueVisitorTracker tracker = new();
		tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA);

		Assert.True(tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostB));
	}

	[Theory]
	[InlineData("203.0.113.8", Browser)]
	[InlineData("203.0.113.7", "Mozilla/5.0 (Macintosh; Intel Mac OS X 14.7; rv:133.0) Gecko/20100101 Firefox/133.0")]
	public void DifferentIpOrUserAgent_IsNew(string ip, string userAgent)
	{
		UniqueVisitorTracker tracker = new();
		tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA);

		Assert.True(tracker.IsFirstVisit(Today, ip, userAgent, PostA));
	}

	[Fact]
	public void NextDay_ForgetsYesterdaysVisitors()
	{
		UniqueVisitorTracker tracker = new();
		tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA);

		Assert.True(tracker.IsFirstVisit(Today.AddDays(1), "203.0.113.7", Browser, PostA));
		Assert.False(tracker.IsFirstVisit(Today.AddDays(1), "203.0.113.7", Browser, PostA));
	}

	[Fact]
	public void LateViewFromThePreviousDay_IsNotCountedAsNew()
	{
		UniqueVisitorTracker tracker = new();
		tracker.IsFirstVisit(Today.AddDays(1), "203.0.113.7", Browser, PostA);

		// A request that started before midnight must not wipe the new day's set.
		Assert.False(tracker.IsFirstVisit(Today, "203.0.113.9", Browser, PostA));
		Assert.False(tracker.IsFirstVisit(Today.AddDays(1), "203.0.113.7", Browser, PostA));
	}

	[Fact]
	public void MissingIpAndUserAgent_StillDedupe()
	{
		UniqueVisitorTracker tracker = new();

		Assert.True(tracker.IsFirstVisit(Today, null, null, PostA));
		Assert.False(tracker.IsFirstVisit(Today, null, null, PostA));
	}

	[Fact]
	public void PastCapacity_NewVisitorsAreNotCounted()
	{
		UniqueVisitorTracker tracker = new(capacity: 2);

		Assert.True(tracker.IsFirstVisit(Today, "203.0.113.1", Browser, PostA));
		Assert.True(tracker.IsFirstVisit(Today, "203.0.113.2", Browser, PostA));
		Assert.False(tracker.IsFirstVisit(Today, "203.0.113.3", Browser, PostA));

		// A new day starts with an empty set again.
		Assert.True(tracker.IsFirstVisit(Today.AddDays(1), "203.0.113.3", Browser, PostA));
	}

	[Fact]
	public void Expire_AfterMidnight_DropsYesterdaysSaltAndHashes()
	{
		UniqueVisitorTracker tracker = new();
		tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA);

		tracker.Expire(Today.AddDays(1));

		Assert.Equal(0, tracker.Count);
		Assert.True(tracker.IsFirstVisit(Today.AddDays(1), "203.0.113.7", Browser, PostA));
	}

	[Fact]
	public void Expire_OnTheSameDay_KeepsTheHashes()
	{
		UniqueVisitorTracker tracker = new();
		tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA);

		tracker.Expire(Today);

		Assert.Equal(1, tracker.Count);
		Assert.False(tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA));
	}

	[Fact]
	public void AfterExpire_ALateViewFromTheExpiredDay_IsNotCounted()
	{
		UniqueVisitorTracker tracker = new();
		tracker.IsFirstVisit(Today, "203.0.113.7", Browser, PostA);
		tracker.Expire(Today.AddDays(1));

		Assert.False(tracker.IsFirstVisit(Today, "203.0.113.8", Browser, PostA));
		Assert.Equal(0, tracker.Count);
	}
}
