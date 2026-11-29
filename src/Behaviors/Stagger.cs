namespace VL.TextInterpolation.Behaviors;

/// <summary>
/// Elements start in sequence and overlap — a cascading reveal. <paramref name="Amount"/> 0 = all
/// move together, → 1 = fully sequential. Each element still gets the full journey, compressed
/// into its own window.
/// </summary>
public sealed record Stagger(float Amount = 0.5f) : IBehavior
{
    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress, int steps = 0, int longest = 0)
    {
        if (count <= 1) return progress;
        float a = Math.Clamp(Amount, 0f, 0.999f);
        float offset = a * index / (count - 1);
        return Math.Clamp((progress - offset) / (1f - a), 0f, 1f);
    }
}
