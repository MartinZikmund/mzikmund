namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// A folded query word. <see cref="IsFuzzy"/> is set when nothing in the index starts with it,
/// so it is matched as a likely typo instead.
/// </summary>
public readonly record struct SearchQueryTerm(string Text, bool IsFuzzy = false)
{
	public bool Matches(string term) =>
		term.StartsWith(Text, StringComparison.Ordinal) ||
		(IsFuzzy && SearchText.IsWithinOneEdit(Text, term));
}
