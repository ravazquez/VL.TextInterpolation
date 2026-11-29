namespace VL.TextInterpolation.Behaviors;

/// <summary>
/// A soft completion front sweeps across the elements like a wave: each element eases from 0 to 1
/// as the front passes it. <paramref name="Width"/> = how wide the front is, against the text
/// (small = a sharp edge, each element turning over almost at once; 1 = as wide as the text, each
/// element easing over half the progress — the first from 0 to ½, the last from ½ to 1).
/// </summary>
public sealed record Wave(float Width = 0.35f) : IBehavior
{
    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress, int steps = 0, int longest = 0)
    {
        if (count <= 1) return progress;
        float w = Math.Clamp(Width, 0.001f, 1f);
        float pos = (float)index / (count - 1);
        float t = Math.Clamp((progress * (1f + w) - pos) / w, 0f, 1f);
        return t * t * (3f - 2f * t); // smoothstep: the wave's soft edge
    }
}
