using VL.TextInterpolation.Navigation;

namespace VL.TextInterpolation.Pairings;

/// <summary>
/// Pairs source units with target units, producing tracks (docs/DESIGN.md §7). Runs at
/// any granularity — the units are just strings (characters, words, lines). Built in:
/// <see cref="Ordered"/> (the default), <see cref="Positional"/> and <see cref="Closest"/>.
/// </summary>
public interface IPairing
{
    /// <summary>Pairs two unit sequences into a set of tracks (paired / appear / disappear).</summary>
    /// <param name="source">The source units, in order.</param>
    /// <param name="target">The target units, in order.</param>
    /// <param name="navigator">The lerp's navigator — for pairings that pair by its distance (<see cref="Closest"/>).</param>
    IReadOnlyList<Track> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target, Navigator navigator);
}
