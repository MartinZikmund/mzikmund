namespace MZikmund.Web.Core.Features.ShortLinks;

/// <summary>
/// Expected, client-facing failures of the short link handlers. The message is safe to show.
/// </summary>
public abstract class ShortLinkException : Exception
{
	protected ShortLinkException(string message)
		: base(message)
	{
	}
}

public sealed class ShortLinkValidationException : ShortLinkException
{
	public ShortLinkValidationException(string message)
		: base(message)
	{
	}
}

public sealed class ShortLinkConflictException : ShortLinkException
{
	public ShortLinkConflictException(string slug)
		: base($"The slug '{slug}' is already taken.")
	{
	}
}

public sealed class ShortLinkNotFoundException : ShortLinkException
{
	public ShortLinkNotFoundException(string message)
		: base(message)
	{
	}
}
