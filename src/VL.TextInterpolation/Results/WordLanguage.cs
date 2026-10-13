namespace VL.TextInterpolation.Results;

/// <summary>
/// Per-word language, with the character range it spans (the index linkage back to
/// <see cref="CoreResult"/>, docs/DESIGN.md §10).
/// </summary>
/// <param name="Word">The word as currently rendered.</param>
/// <param name="Languages">The word's languages — the full set (a shared spelling has several); empty if unknown.</param>
/// <param name="Start">Index of this word's first character in the output text.</param>
/// <param name="Length">Number of characters this word spans.</param>
public readonly record struct WordLanguage(string Word, IReadOnlyList<string> Languages, int Start, int Length);
