using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>
/// How the navigator travels from A to B (docs/DESIGN.md §3).
/// </summary>
public enum TravelMode
{
    /// <summary>
    /// Step through neighbors, each step judged by the mixed distance, several paths explored side
    /// by side. Works in every space — it only needs distances and proposals.
    /// </summary>
    Walk,

    /// <summary>
    /// The default. Draw the straight line from A to B through the coordinates of an
    /// <see cref="ICoordinateSpace"/> (meaning, sound) and pick the elements lying along it — the
    /// true gradient between the two. Where no space in the mix has coordinates (spelling, look,
    /// characters), or an endpoint has none, the journey walks.
    /// </summary>
    Gradient,
}
