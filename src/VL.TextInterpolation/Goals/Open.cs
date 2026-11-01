namespace VL.TextInterpolation.Goals;

/// <summary>
/// An open-ended goal with no destination: the navigator wanders for up to MaxSteps steps,
/// chosen only by what each step costs and by the affinities (docs/DESIGN.md §8). This is the
/// §3 walk with the "remaining" term removed — proof that the target-as-scorer seam generalizes.
/// </summary>
public sealed class Open : IGoal
{
    /// <inheritdoc />
    public string? Target => null;

    /// <inheritdoc />
    public float Remaining(string candidate, Func<string, string, float> distance) => 0f;

    /// <inheritdoc />
    public bool IsReached(string candidate, Func<string, string, float> distance) => false;
}
