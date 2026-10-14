using VL.TextInterpolation.Navigation;

namespace VL.TextInterpolation.Pairings;

/// <summary>
/// Closest pairing (docs/DESIGN.md §7): units pair in order, each with the closest unit by the
/// navigator's distance — and a unit appears or disappears when that lines the others up
/// closer. By spelling, "cold dark night" → "warm bright day" pairs dark→warm and night→bright,
/// so "cold" disappears and "day" appears. Siblings: <see cref="Ordered"/>, <see cref="Positional"/>.
/// </summary>
public sealed class Closest : IPairing
{
    /// <inheritdoc />
    public IReadOnlyList<Track> Pair(IReadOnlyList<string> source, IReadOnlyList<string> target, Navigator navigator)
        => Alignment.Pair(source, target, (a, b) => navigator.Distance(a, b), unpairedCost: 1.0);
}
