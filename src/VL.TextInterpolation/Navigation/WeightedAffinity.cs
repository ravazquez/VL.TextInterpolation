using VL.TextInterpolation.Affinities;

namespace VL.TextInterpolation.Navigation;

/// <summary>An affinity paired with its weight in a navigator (docs/DESIGN.md §4).</summary>
public sealed record WeightedAffinity(IAffinity Affinity, float Weight);
