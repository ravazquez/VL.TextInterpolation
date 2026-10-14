namespace VL.TextInterpolation.Spaces;

/// <summary>
/// A space that knows which languages each element belongs to (<see cref="Semantic"/>,
/// <see cref="Phonetic"/>). Lets a lerp attach a per-word
/// <see cref="Results.LanguageResult"/> — which languages each rendered word belongs to as the
/// journey crosses language borders (docs/DESIGN.md §10).
/// </summary>
public interface ILanguageAware
{
    /// <summary>ISO codes of every language the element has a reading in — the full set; empty when the element is not in the loaded data.</summary>
    IReadOnlyList<string> LanguagesOf(string element);
}
