using MZikmund.DataContracts.ShortLinks;
using MZikmund.Models.Dialogs;
using MZikmund.Services.Localization;

namespace MZikmund.ViewModels.Admin;

public partial class AddOrUpdateShortLinkDialogViewModel : DialogViewModel
{
	public AddOrUpdateShortLinkDialogViewModel()
	{
		Mode = DialogMode.Add;
		IsPermanent = true;
	}

	public AddOrUpdateShortLinkDialogViewModel(ShortLink link)
	{
		ArgumentNullException.ThrowIfNull(link);

		Mode = DialogMode.Edit;
		Slug = link.Slug;
		TargetUrl = link.TargetUrl ?? "";
		IsPermanent = link.IsPermanent;
		IsPostLink = link.PostId is not null;
		PostTitle = link.PostTitle ?? "";
		ClickCount = link.ClickCount;
	}

	public override string Title => Localizer.Instance.GetString($"{Mode}ShortLink");

	public DialogMode Mode { get; }

	public bool IsEditing => Mode == DialogMode.Edit;

	public string SecondaryButtonText => IsEditing ? Localizer.Instance.GetString("Delete") : string.Empty;

	/// <summary>The link follows a post, so there is no target to edit.</summary>
	public bool IsPostLink { get; }

	public bool IsUrlLink => !IsPostLink;

	public string PostTitle { get; } = "";

	public long ClickCount { get; }

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsValid))]
	public partial string Slug { get; set; } = "";

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(IsValid))]
	public partial string TargetUrl { get; set; } = "";

	[ObservableProperty]
	public partial bool IsPermanent { get; set; }

	/// <summary>A new link may leave the slug empty to get a random one.</summary>
	public bool IsValid
	{
		get
		{
			var slug = ShortLinkRules.NormalizeSlug(Slug);
			var slugIsValid = slug.Length == 0 ? !IsEditing : ShortLinkRules.IsValidSlug(slug);
			return slugIsValid && (IsPostLink || ShortLinkRules.IsValidTargetUrl(TargetUrl.Trim()));
		}
	}

	public ShortLink ToShortLink() => new()
	{
		Slug = ShortLinkRules.NormalizeSlug(Slug),
		TargetUrl = IsPostLink ? null : TargetUrl.Trim(),
		IsPermanent = IsPermanent,
	};
}
