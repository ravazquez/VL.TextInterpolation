namespace VL.TextInterpolation.Navigation;

/// <summary>
/// An ordered list of anchor elements (words or characters) the path must pass through
/// (docs/DESIGN.md §8).
/// Plain A→B is the two-anchor case; waypoints are simply additional anchors. The
/// navigator fills the gaps between consecutive anchors with the connected space(s).
/// </summary>
public sealed record Route(IReadOnlyList<string> Anchors)
{
    /// <summary>A simple two-anchor route from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static Route Between(string from, string to) => new(new[] { from, to });

    /// <summary>A route that passes through the given waypoints in order.</summary>
    public static Route Via(string from, IEnumerable<string> waypoints, string to) =>
        new(new[] { from }.Concat(waypoints).Append(to).ToList());
}
