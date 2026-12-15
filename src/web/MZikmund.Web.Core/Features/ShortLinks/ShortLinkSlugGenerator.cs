using System.Security.Cryptography;

namespace MZikmund.Web.Core.Features.ShortLinks;

internal static class ShortLinkSlugGenerator
{
	public const int DefaultLength = 4;

	// No 0/o, 1/l/i: short links get read aloud and typed from slides.
	private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789";

	public static string Generate(int length = DefaultLength) => RandomNumberGenerator.GetString(Alphabet, length);
}
