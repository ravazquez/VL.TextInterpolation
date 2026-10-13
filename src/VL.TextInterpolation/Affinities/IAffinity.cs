namespace VL.TextInterpolation.Affinities;

/// <summary>
/// A preference that re-ranks candidates without proposing any (docs/DESIGN.md §4).
/// Returns a penalty for a candidate: 0 = no objection, higher = less preferred.
/// Affinities are weighted peer-scorers added into the navigator's score; the only
/// difference from a space is that an affinity cannot propose candidates.
/// </summary>
/// <remarks>
/// Examples: brevity (prefer short words), prefer-common, prefer-a-letter,
/// prefer-a-language. "Prefer a language" is just an affinity, not a special mode.
/// Scale note: the penalty joins a different score per mode — Walk adds it to
/// Stride·distance², Gradient to the raw step distance — so one weight can bite
/// differently across modes. A shared normalisation is an open tuning item
/// (docs/DESIGN.md §3); calibrate weights per mode for now.
/// </remarks>
public interface IAffinity
{
    /// <summary>Display name for UI / debugging.</summary>
    string Name { get; }

    /// <summary>Penalty for choosing <paramref name="candidate"/>: 0 = neutral, higher = disprefer.</summary>
    float Penalty(string candidate);
}
