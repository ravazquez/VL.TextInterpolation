using VL.TextInterpolation.Affinities;

namespace VL.TextInterpolation.Navigation;

/// <summary>An affinity paired with its weight, on the space it belongs to (<see cref="SpaceOptions.Affinities"/>; docs/DESIGN.md §4).</summary>
public sealed record WeightedAffinity(IAffinity Affinity, float Weight);
