namespace VL.TextInterpolation.Navigation;

/// <summary>
/// A space that knows which language each element belongs to (e.g. <see cref="SemanticSpace"/>
/// over a multilingual pack). Lets a lerp attach a per-word
/// <see cref="Results.LanguageResult"/> — which language each rendered word is in as the
/// journey crosses language borders (docs/DESIGN.md §10).
/// </summary>
public interface ILanguageAware
{
    /// <summary>ISO code of the element's language, or "" when unknown.</summary>
    IReadOnlyList<string> LanguagesOf(string element);
}
