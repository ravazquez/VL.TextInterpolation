namespace VL.TextInterpolation.Goals;

/// <summary>
/// An open-ended goal with no destination: the navigator wanders, taking small steps
/// shaped only by stride and affinities (docs/DESIGN.md §8). This is the §6 loop with
/// the "remaining" term removed — proof that the target-as-scorer seam generalises.
/// </summary>
public sealed class WandererGoal : IGoal
{
    /// <inheritdoc />
    public string? Anchor => null;

    /// <inheritdoc />
    public float Remaining(string candidate, Func<string, string, float> distance) => 0f;

    /// <inheritdoc />
    public bool IsReached(string candidate, Func<string, string, float> distance) => false;
}
