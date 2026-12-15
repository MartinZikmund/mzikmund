using Microsoft.EntityFrameworkCore;
using MZikmund.DataContracts.ShortLinks;
using MZikmund.Web.Configuration;
using MZikmund.Web.Data;
using MZikmund.Web.Data.Entities;

namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>
/// Validation, projection and persistence shared by the short link handlers.
/// </summary>
internal static class ShortLinkStore
{
	private const int MaxGenerateAttempts = 8;

	public static ShortLink ToDto(ShortLinkEntity link, string? postTitle, ShortLinksOptions options) => new()
	{
		Id = link.Id,
		Slug = link.Slug,
		TargetUrl = link.TargetUrl,
		PostId = link.PostId,
		PostTitle = postTitle,
		IsPermanent = link.IsPermanent,
		ClickCount = link.ClickCount,
		CreatedDate = new DateTimeOffset(DateTime.SpecifyKind(link.CreatedOn, DateTimeKind.Utc)),
		LastClickedDate = link.LastClickedOn is { } clicked ? new DateTimeOffset(DateTime.SpecifyKind(clicked, DateTimeKind.Utc)) : null,
		ShortUrl = $"https://{options.Host}/{link.Slug}",
	};

	public static string ValidateSlug(string? slug)
	{
		var normalized = ShortLinkRules.NormalizeSlug(slug);
		if (!ShortLinkRules.IsValidSlug(normalized))
		{
			throw new ShortLinkValidationException(
				$"A slug needs 1 to {ShortLinkRules.MaxSlugLength} lowercase letters, digits, '-' or '_', and must start and end with a letter or digit.");
		}

		return normalized;
	}

	public static string ValidateTargetUrl(string? targetUrl, ShortLinksOptions options)
	{
		var trimmed = targetUrl?.Trim();
		if (!ShortLinkRules.IsValidTargetUrl(trimmed))
		{
			throw new ShortLinkValidationException("The target must be an http(s) URL or a site path starting with '/'.");
		}

		if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && options.IsShortHost(uri.Host))
		{
			throw new ShortLinkValidationException("A short link cannot point at the short domain itself.");
		}

		return trimmed!;
	}

	public static Task<bool> SlugExistsAsync(DatabaseContext db, string slug, Guid? exceptId, CancellationToken ct) =>
		db.ShortLink.AnyAsync(l => l.Slug == slug && l.Id != exceptId, ct);

	/// <summary>Random slug that is free right now; grows longer if the short ones keep colliding.</summary>
	public static async Task<string> GenerateFreeSlugAsync(DatabaseContext db, CancellationToken ct)
	{
		for (var attempt = 0; attempt < MaxGenerateAttempts; attempt++)
		{
			var slug = ShortLinkSlugGenerator.Generate(ShortLinkSlugGenerator.DefaultLength + (attempt / 2));
			if (!await SlugExistsAsync(db, slug, null, ct))
			{
				return slug;
			}
		}

		throw new InvalidOperationException("Could not generate a free short link slug.");
	}

	/// <summary>Saves, turning a lost race on the unique slug index into a conflict.</summary>
	public static async Task SaveAsync(DatabaseContext db, ShortLinkEntity link, CancellationToken ct)
	{
		try
		{
			await db.SaveChangesAsync(ct);
		}
		catch (DbUpdateException) when (IsSlugTakenByAnother(db, link))
		{
			throw new ShortLinkConflictException(link.Slug);
		}
	}

	private static bool IsSlugTakenByAnother(DatabaseContext db, ShortLinkEntity link) =>
		db.ShortLink.AsNoTracking().Any(l => l.Slug == link.Slug && l.Id != link.Id);
}
