namespace VL.TextInterpolation;

/// <summary>
/// A behavior shapes each element's LOCAL progress from the global progress (docs/DESIGN.md §5) —
/// stagger, wave, shuffle, typewriter. Behaviors are internal to the performance: they decide how
/// the one global progress is distributed across the elements of a lerp. Whole-timeline shapers
/// (bounce, ping-pong, easing) stay OUTSIDE the library — just drive the progress pin.
/// Behaviors stack: each shapes the output of the previous one.
/// </summary>
public interface IBehavior
{
    /// <summary>The local progress of element <paramref name="index"/> of <paramref name="count"/> at global <paramref name="progress"/>.</summary>
    float LocalProgress(int index, int count, float progress);
}

/// <summary>
/// Elements start in sequence and overlap — a cascading reveal. <paramref name="Amount"/> 0 = all
/// move together, → 1 = fully sequential. Each element still gets the full journey, compressed
/// into its own window.
/// </summary>
public sealed record Stagger(float Amount = 0.5f) : IBehavior
{
    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress)
    {
        if (count <= 1) return progress;
        float a = Math.Clamp(Amount, 0f, 0.999f);
        float offset = a * index / (count - 1);
        return Math.Clamp((progress - offset) / (1f - a), 0f, 1f);
    }
}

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

/// <summary>
/// Elements resolve strictly one after another, left to right — like typing. Element i completes
/// its whole journey inside the i-th slice of the global progress.
/// </summary>
public sealed record Typewriter : IBehavior
{
    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress)
    {
        if (count <= 1) return progress;
        return Math.Clamp(progress * count - index, 0f, 1f);
    }
}

/// <summary>
/// Like <see cref="Typewriter"/>, but the elements resolve in a seeded random order —
/// reproducible chaos. Same <paramref name="Seed"/> = same order every run.
/// </summary>
public sealed record Shuffle(int Seed = 1) : IBehavior
{
    // Permutations cached by (seed, count) — outside the record, so instances stay
    // immutable (value equality holds) and Sample stays a pure, thread-safe read.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int Seed, int Count), int[]>
        s_orders = new();

    /// <inheritdoc />
    public float LocalProgress(int index, int count, float progress)
    {
        if (count <= 1) return progress;
        var order = s_orders.GetOrAdd((Seed, count), static key =>
        {
            var order = Enumerable.Range(0, key.Count).ToArray();
            var rng = new Random(key.Seed);
            for (int i = key.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            return order;
        });
        return Math.Clamp(progress * count - order[index], 0f, 1f);
    }
}
