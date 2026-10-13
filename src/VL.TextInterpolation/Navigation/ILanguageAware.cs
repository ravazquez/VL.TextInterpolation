namespace VL.TextInterpolation.Navigation;

/// <summary>
/// A space that knows which languages each element belongs to (<see cref="SemanticSpace"/>,
/// <see cref="PhoneticSpace"/>). Lets a lerp attach a per-word
/// <see cref="Results.LanguageResult"/> — which languages each rendered word belongs to as the
/// journey crosses language borders (docs/DESIGN.md §10).
/// </summary>
public interface ILanguageAware
{
    /// <summary>ISO codes of every language the element has a reading in — the full set; empty when unknown.</summary>
    IReadOnlyList<string> LanguagesOf(string element);
}
