using VL.TextInterpolation.Navigation;

namespace VL.TextInterpolation.Pairings;

/// <summary>
/// Positional pairing (docs/DESIGN.md §7): each unit pairs with the unit in its place, always —
/// texts with the same number of units never make one appear or disappear ("the cat sat" →
/// "cat sat down" pairs the→cat, cat→sat, sat→down). When the counts differ, only the extra
/// units appear or disappear, where units both texts share line up best ("the cat" → "the big
/// cat": "big" appears). Siblings: <see cref="Ordered"/>, <see cref="Closest"/>.
/// </summary>
public sealed class Positional : IPairing
{
    /// <inheritdoc />
    public IReadOnlyList<Track> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target, Navigator navigator)
        // Leaving a unit unpaired costs more than every pairing together could, so the
        // alignment leaves only the count difference unpaired.
        => Alignment.Pair(source, target, Alignment.Identity, unpairedCost: Math.Min(source.Count, target.Count) + 1.0);
}
