using VL.TextInterpolation.Navigation;

namespace VL.TextInterpolation.Pairings;

/// <summary>
/// Ordered pairing, the default (docs/DESIGN.md §7): units pair in order, each with the unit in
/// its place — "cold dark night" → "warm bright day" pairs cold→warm, dark→bright, night→day —
/// except where lining up units both texts share keeps them still: "the cat sat" → "cat sat
/// down" keeps cat and sat, "the" disappears and "down" appears (one shared unit alone does not
/// shift its neighbors). When the counts differ, the extra units appear or disappear where the
/// shared ones line up.
/// Siblings: <see cref="Positional"/> (never shifts), <see cref="Closest"/> (lines up similar units).
/// </summary>
public sealed class Ordered : IPairing
{
    /// <inheritdoc />
    public IReadOnlyList<Track> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target, Navigator navigator)
        => Alignment.Pair(source, target, Alignment.Identity, unpairedCost: 1.0);
}
