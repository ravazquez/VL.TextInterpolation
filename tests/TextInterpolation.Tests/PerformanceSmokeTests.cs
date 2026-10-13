using System.Diagnostics;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Smoke tests for the §13 performance principle: planning is one-time, sampling is per-frame
/// and cheap. Bounds are deliberately loose (slow CI must not flake) — they catch order-of-
/// magnitude regressions (an accidental per-frame re-plan, an O(n²) sample), not tuning drift.
/// </summary>
public class PerformanceSmokeTests
{
    [Fact]
    public void Multi_paragraph_texts_plan_in_seconds_and_sample_in_microseconds()
    {
        // Two ~150-word texts over a small vocabulary — plenty of tracks, appears, disappears.
        var vocab = new[]
        {
            "the", "cat", "cot", "cog", "dog", "big", "dig", "bog", "bat", "bad",
            "dad", "sun", "son", "run", "ran", "fan", "far", "car", "care", "core",
        };
        var rng = new Random(42);
        string Text(int words) => string.Join(' ',
            Enumerable.Range(0, words).Select(_ => vocab[rng.Next(vocab.Length)]));
        string source = Text(150), target = Text(140);

        var sw = Stopwatch.StartNew();
        var lerp = new TextLerp(source, target, new Navigator(new OrthographicSpace(vocab)));
        sw.Stop();
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10),
            $"planning two ~150-word texts took {sw.Elapsed.TotalSeconds:F1}s");

        // Warm up, then time a scrub: 1000 samples ≈ 16 s of 60 fps animation.
        _ = lerp.Sample(0.5f);
        sw.Restart();
        for (int i = 0; i <= 1000; i++)
            _ = lerp.Sample(i / 1000f);
        sw.Stop();
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2),
            $"1000 samples took {sw.Elapsed.TotalMilliseconds:F0}ms — sampling should be per-frame cheap");
    }
}
