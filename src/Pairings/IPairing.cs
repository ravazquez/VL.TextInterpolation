using VL.TextInterpolation.Navigation;

namespace VL.TextInterpolation.Pairings;

/// <summary>
/// Pairs a line's source elements with its target elements (docs/DESIGN.md §7), each pair a
/// journey, of words or characters, at the navigator's granularity. Lines and blocks are paired by
/// the lerp itself, by how alike their texts are, whichever pairing is chosen. Built in:
/// <see cref="Ordered"/> (the default), <see cref="Positional"/> and <see cref="Closest"/>.
/// </summary>
public interface IPairing
{
    /// <summary>Pairs two unit sequences: pairs that travel, appear or disappear.</summary>
    /// <param name="source">The source units, in order.</param>
    /// <param name="target">The target units, in order.</param>
    /// <param name="navigator">The lerp's navigator, for pairings that pair by its distance (<see cref="Closest"/>).</param>
    IReadOnlyList<Pair> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target, Navigator navigator);
}
