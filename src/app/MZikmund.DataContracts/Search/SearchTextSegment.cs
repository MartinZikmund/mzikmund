namespace MZikmund.DataContracts.Search;

/// <summary>
/// A run of plain text. Runs with <see cref="IsMatch"/> set matched the query and should be highlighted.
/// </summary>
/// <remarks>
/// Highlighting travels as structure rather than markup, so no client ever has to trust HTML from the API.
/// </remarks>
public record SearchTextSegment(string Text, bool IsMatch);
