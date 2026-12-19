namespace VL.TextInterpolation.Affinities;

/// <summary>
/// Language: prefers words of certain languages (docs/DESIGN.md §4) — the "scenic tour through
/// cousin languages" is this affinity, not a mode. <see cref="Languages"/> are the languages it
/// prefers: a word with a reading in one of them costs nothing, any other word costs 1. A word's
/// languages come from the language-aware spaces in the mix (Phonetic, Semantic); with none in
/// the mix, every word costs the same and the affinity has no effect. So that there are words of
/// those languages to choose, a walk's language-aware spaces also offer their nearest words in
/// them (king → queen by meaning, all seven languages loaded, preferring Spanish: king → tito →
/// reinado → príncipe → soberano → dama → queen).
/// </summary>
public sealed class Language : IAffinity
{
    private readonly HashSet<string> _preferred;

    /// <summary>Creates the affinity.</summary>
    /// <param name="languages">The preferred languages (ISO codes, e.g. "es").</param>
    public Language(IReadOnlyList<string> languages)
    {
        Languages = (languages ?? Array.Empty<string>())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(l => l, StringComparer.Ordinal)
            .ToArray();
        _preferred = new HashSet<string>(Languages, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The preferred languages (ISO codes), in ordinal order.</summary>
    public IReadOnlyList<string> Languages { get; }

    /// <inheritdoc />
    public string Name => $"Language ({string.Join(", ", Languages)})";

    /// <inheritdoc />
    public float Penalty(string candidate, IReadOnlyList<string> languages)
    {
        foreach (var language in languages)
            if (_preferred.Contains(language))
                return 0f;
        return 1f;
    }
}
