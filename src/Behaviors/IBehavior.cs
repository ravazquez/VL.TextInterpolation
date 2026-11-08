namespace VL.TextInterpolation.Behaviors;

/// <summary>
/// A behavior shapes each element's LOCAL progress from the global progress (docs/DESIGN.md §5) —
/// stagger, wave, shuffle, typewriter. Behaviors are internal to the performance: they decide how
/// the one global progress is distributed across the elements of a lerp. Whole-timeline shapers
/// (bounce, ping-pong, easing) stay OUTSIDE the library — just drive the progress pin.
/// Behaviors stack: each shapes the output of the previous one.
/// </summary>
public interface IBehavior
{
    /// <summary>The local progress of element <paramref name="index"/> of <paramref name="count"/> at global <paramref name="progress"/>.</summary>
    float LocalProgress(int index, int count, float progress);
}
