namespace VL.TextInterpolation.Behaviors;

/// <summary>
/// Every element takes its steps at the same pace, like the flaps of a split-flap board: the
/// longest journey sets the pace, and every shorter one arrives early and holds. Along A–Z,
/// B → T (18 steps) is still turning when E → O (10 steps) has arrived. Without it, every journey
/// spreads over the whole progress, so a short one steps slowly and a long one quickly. Elements
/// that stay as they are, or appear or leave whole, keep their own pace. Stack it after
/// <see cref="Stagger"/> to let the elements set off one after another.
/// </summary>
public sealed record Steady : IBehavior
{
    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress, int steps = 0, int longest = 0)
        => steps <= 0 || longest <= steps ? progress : Math.Min(1f, progress * longest / steps);
}
