using MZikmund.DataContracts.Videos;
using MZikmund.ViewModels.Items;

namespace MZikmund.App.Core.Tests.ViewModels;

public class VideoCardViewModelTests
{
	private static VideoCardViewModel Create(string description) => new(new VideoDto
	{
		VideoId = "id",
		Title = "Title",
		Description = description,
		ThumbnailUrl = "https://example.test/thumbnail.jpg",
		PublishedDate = DateTimeOffset.UtcNow,
		YouTubeUrl = "https://example.test/watch",
	});

	[Fact]
	public void CardSummary_JoinsParagraphsIntoOneRunOfText()
	{
		var card = Create("First paragraph.\r\n\r\nSecond  paragraph.\n");

		Assert.Equal("First paragraph. Second paragraph.", card.CardSummary);
	}

	[Fact]
	public void CardSecondaryMeta_NamesTheSource()
	{
		var card = Create("");

		Assert.Equal("YouTube", card.CardSecondaryMeta);
		Assert.True(card.HasCardSecondaryMeta);
		Assert.False(card.HasCardBadge);
		Assert.True(card.IsVideo);
	}
}
