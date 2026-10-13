using VL.TextInterpolation.Spaces;

namespace VL.TextInterpolation.Navigation;

/// <summary>A space paired with its blend weight in a navigator (docs/DESIGN.md §5).</summary>
public sealed record WeightedSpace(ISpace Space, float Weight);
