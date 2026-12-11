using System.Globalization;
using MZikmund.DataContracts.Search;
using MZikmund.Services.Localization;

namespace MZikmund.ViewModels.Items;

public sealed class SearchTopicItemViewModel
{
	public SearchTopicItemViewModel(SearchTopic topic) => Topic = topic;

	public SearchTopic Topic { get; }

	public string DisplayName => Topic.DisplayName;

	public string PostCount => Topic.PostCount.ToString(CultureInfo.CurrentCulture);

	public bool IsTag => Topic.Kind == SearchTopicKind.Tag;

	public string AccessibleName => string.Format(
		CultureInfo.CurrentCulture,
		Localizer.Instance.GetString(IsTag ? "SearchTagNameFormat" : "SearchCategoryNameFormat"),
		Topic.DisplayName,
		Topic.PostCount);
}
