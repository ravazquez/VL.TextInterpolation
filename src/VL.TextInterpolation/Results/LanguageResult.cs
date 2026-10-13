namespace VL.TextInterpolation.Results;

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
