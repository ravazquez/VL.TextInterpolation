namespace VL.TextInterpolation.Results;

/// <summary>
/// Per-word language, with the character range it spans (the index linkage back to
/// <see cref="CoreResult"/>, docs/DESIGN.md §10).
/// </summary>
/// <param name="Word">The word as currently rendered.</param>
/// <param name="Languages">The word's languages — the full set (a shared spelling has several); empty if unknown.</param>
/// <param name="CharStart">Index of this word's first character in the output text.</param>
/// <param name="CharLength">Number of characters this word spans.</param>
public readonly record struct WordLanguage(string Word, IReadOnlyList<string> Languages, int CharStart, int CharLength);

/// <summary>
/// Injected whenever a language-aware space (Semantic, Phonetic) is in the mix: which
/// languages each rendered word belongs to as the journey crosses language borders — the
/// union over all language-aware spaces (docs/DESIGN.md §10). Absent otherwise.
/// </summary>
public sealed class LanguageResult : IResultComponent
{
    /// <summary>Creates a per-word language result.</summary>
    public LanguageResult(IReadOnlyList<WordLanguage> words) => Words = words;

    /// <summary>One entry per word, in text order.</summary>
    public IReadOnlyList<WordLanguage> Words { get; }

    /// <inheritdoc />
    public Granularity Granularity => Granularity.Word;
}
