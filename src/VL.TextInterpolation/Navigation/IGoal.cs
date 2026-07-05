namespace VL.TextInterpolation.Navigation;

/// <summary>
/// The destination, modelled as a scorer (docs/DESIGN.md §8 — the keystone seam).
/// The navigator never assumes the target is a word; it only asks the goal how much
/// "remaining" cost a candidate has. A fixed target word (<see cref="WordGoal"/>) is
/// the simplest goal; an open-ended <see cref="WandererGoal"/> has no pull at all.
/// </summary>
public interface IGoal
{
    /// <summary>
    /// The concrete target word, if this goal has one — used for graceful arrival (when the
    /// walk can't reach the goal through real neighbours, the navigator appends the anchor
    /// as the final jump). Null for open-ended goals.
    /// </summary>
    string? Anchor { get; }

    /// <summary>
    /// Remaining cost from <paramref name="candidate"/> to the goal, measured with the
    /// navigator's mixed <paramref name="distance"/>. 0 means "at the goal".
    /// </summary>
    float Remaining(string candidate, Func<string, string, float> distance);

    /// <summary>Whether <paramref name="candidate"/> counts as having reached the goal.</summary>
    bool IsReached(string candidate, Func<string, string, float> distance);
}

/// <summary>A goal that pulls toward a fixed target word, measured by the navigator's distance.</summary>
public sealed class WordGoal : IGoal
{
    private readonly float _epsilon;

    /// <summary>Creates a goal aiming at <paramref name="target"/>.</summary>
    /// <param name="target">The destination word.</param>
    /// <param name="epsilon">Distance below which the goal is considered reached.</param>
    public WordGoal(string target, float epsilon = 0.0001f)
    {
        Anchor = target;
        _epsilon = epsilon;
    }

    /// <inheritdoc />
    public string? Anchor { get; }

    /// <inheritdoc />
    public float Remaining(string candidate, Func<string, string, float> distance)
        => distance(candidate, Anchor!);

    /// <inheritdoc />
    public bool IsReached(string candidate, Func<string, string, float> distance)
        => distance(candidate, Anchor!) <= _epsilon;
}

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
