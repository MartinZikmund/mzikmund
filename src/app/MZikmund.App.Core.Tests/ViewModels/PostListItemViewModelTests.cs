using Moq;
using MZikmund.DataContracts.Blog;
using MZikmund.ViewModels.Items;
using MZikmund.Web.Core.Services;

namespace MZikmund.App.Core.Tests.ViewModels;

public class PostListItemViewModelTests
{
	public PostListItemViewModelTests() => TestLocalization.EnsureConfigured();

	private static PostListItemViewModel Create(PostListItem item)
	{
		Mock<IMarkdownConverter> markdownConverter = new();
		markdownConverter.Setup(converter => converter.ToPlainText(It.IsAny<string>())).Returns<string>(text => text);
		return new(item, markdownConverter.Object);
	}

	private static Category[] Categories(params string[] names) =>
		names.Select(name => new Category { DisplayName = name }).ToArray();

	[Fact]
	public void CardBadge_ShowsTheFirstCategoryAndCountsTheRest()
	{
		var card = Create(new PostListItem { Categories = Categories("Uno Platform", "WinUI", "C#") });

		Assert.Equal("Uno Platform", card.CardBadge);
		Assert.True(card.HasCardBadge);
		Assert.Equal("+2", card.CardMoreBadges);
		Assert.True(card.HasCardMoreBadges);
	}

	[Fact]
	public void CardBadge_SingleCategoryHasNothingMore()
	{
		var card = Create(new PostListItem { Categories = Categories("Uno Platform") });

		Assert.Equal("Uno Platform", card.CardBadge);
		Assert.False(card.HasCardMoreBadges);
	}

	[Fact]
	public void CardBadge_NoCategoriesShowsNoChip()
	{
		var card = Create(new PostListItem());

		Assert.False(card.HasCardBadge);
		Assert.False(card.HasCardMoreBadges);
	}

	[Fact]
	public void CardSecondaryMeta_ShowsTheReadingTime()
	{
		var card = Create(new PostListItem { ReadingTimeMinutes = 7 });

		Assert.Equal("7 min read", card.CardSecondaryMeta);
		Assert.True(card.HasCardSecondaryMeta);
	}

	[Fact]
	public void CardSecondaryMeta_IsHiddenWhenTheServerReportsNoReadingTime()
	{
		var card = Create(new PostListItem { ReadingTimeMinutes = 0 });

		Assert.False(card.HasCardSecondaryMeta);
	}
}
