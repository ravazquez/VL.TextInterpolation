namespace VL.TextInterpolation.Behaviors;

/// <summary>
/// A behavior shapes each element's LOCAL progress from the global progress (docs/DESIGN.md §5) —
/// stagger, wave, shuffle, typewriter, steady. Behaviors are internal to the performance: they decide
/// how the one global progress is distributed across the elements of a lerp. Whole-timeline shapers
/// (bounce, ping-pong, easing) stay OUTSIDE the library — just drive the progress pin.
/// Behaviors stack: each shapes the output of the previous one.
/// </summary>
public interface IBehavior
{
    /// <summary>The local progress of element <paramref name="index"/> of <paramref name="count"/> at global <paramref name="progress"/>.</summary>
    /// <param name="index">The element's place among the lerp's elements, from 0.</param>
    /// <param name="count">How many elements the lerp has.</param>
    /// <param name="progress">The progress so far: the global one, or what the behaviors before this one made of it.</param>
    /// <param name="steps">How many steps this element's journey takes (B → T along A–Z: 18); 0 when it stays as it is, or appears or leaves whole.</param>
    /// <param name="longest">The most steps any element of the lerp takes.</param>
    float LocalProgress(int index, int count, float progress, int steps = 0, int longest = 0);
}
