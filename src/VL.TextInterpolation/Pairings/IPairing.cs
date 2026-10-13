namespace VL.TextInterpolation.Pairings;

/// <summary>
/// Pairs source units with target units, producing tracks (docs/DESIGN.md §2). Runs at
/// any granularity — the units are just strings (characters, words, lines).
/// </summary>
public interface IPairing
{
    /// <summary>Aligns two unit sequences into a set of tracks (paired / appear / disappear).</summary>
    IReadOnlyList<Track> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target);
}
