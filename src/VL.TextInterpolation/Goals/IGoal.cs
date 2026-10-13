namespace VL.TextInterpolation.Goals;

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
