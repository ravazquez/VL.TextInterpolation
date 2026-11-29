namespace VL.TextInterpolation.Behaviors;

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
    public float LocalProgress(int index, int count, float progress, int steps = 0, int longest = 0)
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
