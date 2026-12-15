using MZikmund.ViewModels.Admin;

namespace MZikmund.Dialogs.Admin;

public sealed partial class AddOrUpdateShortLinkDialog : AddOrUpdateShortLinkDialogBase
{
	public AddOrUpdateShortLinkDialog() => InitializeComponent();
}

public abstract partial class AddOrUpdateShortLinkDialogBase : DialogBase<AddOrUpdateShortLinkDialogViewModel>
{
}
