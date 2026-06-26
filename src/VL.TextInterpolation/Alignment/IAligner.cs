namespace VL.TextInterpolation.Alignment;

/// <summary>
/// Pairs source units with target units, producing tracks (docs/DESIGN.md §2). Runs at
/// any granularity — the units are just strings (characters, words, lines).
/// </summary>
public interface IAligner
{
    /// <summary>Aligns two unit sequences into a set of tracks (paired / appear / disappear).</summary>
    IReadOnlyList<Track> Align(IReadOnlyList<string> source, IReadOnlyList<string> target);
}
