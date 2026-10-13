namespace VL.TextInterpolation.Behaviors;

/// <summary>
/// A soft completion front sweeps across the elements like a wave: each element eases from 0 to 1
/// as the front passes it. <paramref name="Width"/> = how much of the text the front spans
/// (small = sharp edge, 1 = the whole text eases together).
/// </summary>
public sealed record Wave(float Width = 0.35f) : IBehavior
{
    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress)
    {
        if (count <= 1) return progress;
        float w = Math.Clamp(Width, 0.001f, 1f);
        float pos = (float)index / (count - 1);
        float t = Math.Clamp((progress * (1f + w) - pos) / w, 0f, 1f);
        return t * t * (3f - 2f * t); // smoothstep: the wave's soft edge
    }
}
