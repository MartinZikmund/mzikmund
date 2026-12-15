using MZikmund.DataContracts.ShortLinks;
using MZikmund.ViewModels.Admin;

namespace MZikmund.App.Core.Tests.ViewModels.Admin;

public class AddOrUpdateShortLinkDialogViewModelTests
{
	public AddOrUpdateShortLinkDialogViewModelTests() => TestLocalization.EnsureConfigured();

	[Theory]
	[InlineData("", "https://example.com", true)]
	[InlineData("ndc", "https://example.com", true)]
	[InlineData(" NDC ", "/speaking", true)]
	[InlineData("bad slug", "https://example.com", false)]
	[InlineData("ndc", "", false)]
	[InlineData("ndc", "example.com", false)]
	public void NewLink_Validity(string slug, string target, bool expected)
	{
		AddOrUpdateShortLinkDialogViewModel viewModel = new() { Slug = slug, TargetUrl = target };

		Assert.Equal(expected, viewModel.IsValid);
	}

	[Fact]
	public void ExistingLink_NeedsASlug()
	{
		AddOrUpdateShortLinkDialogViewModel viewModel = new(new ShortLink { Id = Guid.NewGuid(), Slug = "ndc", TargetUrl = "https://example.com" });
		Assert.True(viewModel.IsValid);

		viewModel.Slug = "";

		Assert.False(viewModel.IsValid);
	}

	[Fact]
	public void PostLink_HasNoEditableTarget()
	{
		AddOrUpdateShortLinkDialogViewModel viewModel = new(
			new ShortLink { Id = Guid.NewGuid(), Slug = "ab3d", PostId = Guid.NewGuid(), PostTitle = "Hello world", IsPermanent = true });

		Assert.True(viewModel.IsPostLink);
		Assert.True(viewModel.IsValid);
		Assert.Equal("Hello world", viewModel.PostTitle);
	}

	[Fact]
	public void ToShortLink_NormalizesTheSlugAndTrimsTheTarget()
	{
		AddOrUpdateShortLinkDialogViewModel viewModel = new() { Slug = " NDC ", TargetUrl = " https://ndcoslo.com ", IsPermanent = true };

		var link = viewModel.ToShortLink();

		Assert.Equal("ndc", link.Slug);
		Assert.Equal("https://ndcoslo.com", link.TargetUrl);
		Assert.True(link.IsPermanent);
	}

	[Fact]
	public void Validity_FollowsEdits()
	{
		AddOrUpdateShortLinkDialogViewModel viewModel = new();
		List<string?> changed = new();
		viewModel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

		viewModel.TargetUrl = "https://example.com";

		Assert.Contains(nameof(viewModel.IsValid), changed);
	}
}
