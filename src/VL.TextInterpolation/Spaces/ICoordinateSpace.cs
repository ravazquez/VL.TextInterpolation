using VL.TextInterpolation.Navigation;

namespace VL.TextInterpolation.Spaces;

/// <summary>
/// A space whose elements also have coordinates — an actual position for every element, not just
/// pairwise distances (docs/DESIGN.md §2). Semantic places words by their embedding vectors;
/// Phonetic by its weight-scaled feature vectors. Coordinates are what enable
/// <see cref="Navigation.Gradient"/>: the navigator can draw the straight line from A to B
/// through the space and pick the elements that lie along it.
/// </summary>
public interface ICoordinateSpace : ISpace
{
    /// <summary>Number of coordinate dimensions.</summary>
    int Dimensions { get; }

    /// <summary>
    /// Every element with coordinates — one entry per reading, so a spelling shared by several
    /// languages appears once per language (index-aligned with <see cref="CoordinateAt"/>).
    /// </summary>
    IReadOnlyList<string> Elements { get; }

    /// <summary>
    /// The element's coordinates — one per reading (a spelling shared by several languages has
    /// one coordinate per language); empty if this space has no data for it. No reading is
    /// privileged: a journey engages whichever reading fits (see Navigator).
    /// </summary>
    IReadOnlyList<float[]> CoordinatesOf(string element);

    /// <summary>The coordinate of <see cref="Elements"/>[<paramref name="index"/>].</summary>
    float[] CoordinateAt(int index);
}
