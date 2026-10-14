namespace VL.TextInterpolation.Affinities;

/// <summary>
/// Language: prefers words of certain languages (docs/DESIGN.md §4) — the "scenic tour through
/// cousin languages" is this affinity, not a mode. <see cref="Value"/> is the languages it
/// prefers: a word with a reading in one of them costs nothing, any other word costs 1. A word's
/// languages come from the language-aware spaces in the mix (Phonetic, Semantic); with none in
/// the mix, every word costs the same and the affinity has no effect.
/// </summary>
public sealed class Language : IAffinity
{
    private readonly HashSet<string> _preferred;

    /// <summary>Creates the affinity.</summary>
    /// <param name="value">The preferred languages (ISO codes, e.g. "es").</param>
    public Language(IReadOnlyList<string> value)
    {
        Value = (value ?? Array.Empty<string>())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => l.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(l => l, StringComparer.Ordinal)
            .ToArray();
        _preferred = new HashSet<string>(Value, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>The preferred languages (ISO codes), in ordinal order.</summary>
    public IReadOnlyList<string> Value { get; }

    /// <inheritdoc />
    public string Name => $"Language ({string.Join(", ", Value)})";

    /// <inheritdoc />
    public float Penalty(string candidate, IReadOnlyList<string> languages)
    {
        foreach (var language in languages)
            if (_preferred.Contains(language))
                return 0f;
        return 1f;
    }
}
