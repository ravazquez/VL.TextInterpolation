namespace VL.TextInterpolation.Behaviors;

/// <summary>
/// Elements resolve strictly one after another, left to right — like typing. Element i completes
/// its whole journey inside the i-th slice of the global progress.
/// </summary>
public sealed record Typewriter : IBehavior
{
    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress, int steps = 0, int longest = 0)
    {
        if (count <= 1) return progress;
        return Math.Clamp(progress * count - index, 0f, 1f);
    }
}
