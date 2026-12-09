using MZikmund.DataContracts.Blog;

namespace MZikmund.Web.Core.Tests.Contracts;

public class PostUpdatedDateTests
{
	private static readonly DateTimeOffset Published = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

	[Fact]
	public void GetDisplayedUpdatedDate_ReturnsDate_WhenEditedMoreThanADayLater()
	{
		Post post = new() { PublishedDate = Published, LastModifiedDate = Published.AddDays(1).AddMinutes(1) };

		Assert.Equal(post.LastModifiedDate, post.GetDisplayedUpdatedDate());
	}

	[Theory]
	[InlineData(0)]
	[InlineData(60)]
	[InlineData(1440)]
	[InlineData(-5)]
	public void GetDisplayedUpdatedDate_ReturnsNull_WhenEditIsWithinADay(int minutesAfterPublish)
	{
		Post post = new() { PublishedDate = Published, LastModifiedDate = Published.AddMinutes(minutesAfterPublish) };

		Assert.Null(post.GetDisplayedUpdatedDate());
	}

	[Fact]
	public void GetDisplayedUpdatedDate_ReturnsNull_WhenADateIsMissing()
	{
		Assert.Null(new Post { PublishedDate = Published }.GetDisplayedUpdatedDate());
		Assert.Null(new Post { LastModifiedDate = Published.AddDays(5) }.GetDisplayedUpdatedDate());
	}
}
