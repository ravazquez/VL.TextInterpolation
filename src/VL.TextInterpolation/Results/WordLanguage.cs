namespace VL.TextInterpolation.Results;

/// <summary>
/// A rendered word's languages, with the characters it spans — <see cref="Start"/> and
/// <see cref="Length"/> index into <see cref="TextResult.Characters"/> (docs/DESIGN.md §10).
/// </summary>
/// <param name="Word">The word as currently rendered.</param>
/// <param name="Languages">The word's languages — the full set (a shared spelling has several); empty when the word is not in the loaded data.</param>
/// <param name="Start">Index of the word's first character in <see cref="TextResult.Characters"/>.</param>
/// <param name="Length">How many characters (visible characters) the word spans.</param>
public readonly record struct WordLanguage(string Word, IReadOnlyList<string> Languages, int Start, int Length);
