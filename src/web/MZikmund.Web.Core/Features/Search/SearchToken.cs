namespace MZikmund.Web.Core.Features.Search;

/// <summary>
/// A word of the source text: its folded form, and where it sits in the original.
/// </summary>
public readonly record struct SearchToken(string Term, int Start, int Length);
