using System.Diagnostics;
using VL.TextInterpolation.Navigation;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Smoke tests for the §13 performance principle: planning is one-time, sampling is per-frame
/// and cheap. Bounds are deliberately loose (slow CI must not flake) — they catch order-of-
/// magnitude regressions (an accidental per-frame re-plan, an O(n²) sample), not tuning drift.
/// The timings run alone, after the other tests: planning uses every core, so timings taken
/// while other tests plan would measure the machine, not the lerp.
/// </summary>
[Collection(nameof(Timing))]
public class PerformanceSmokeTests
{
    // The openings of two novels (Dickens, A Tale of Two Cities; Melville, Moby-Dick — public
    // domain), each in two blocks: plenty of pairs, appearing and disappearing words.
    private const string Source =
        "It was the best of times, it was the worst of times, it was the age of wisdom, it was the age of " +
        "foolishness,\n\nit was the epoch of belief, it was the epoch of incredulity, it was the season of Light, " +
        "it was the season of Darkness, it was the spring of hope, it was the winter of despair.";

    private const string Target =
        "Call me Ishmael. Some years ago—never mind how long precisely—having little or no money in my purse,\n\n" +
        "and nothing particular to interest me on shore, I thought I would sail about a little and see the watery " +
        "part of the world.";

    [Fact]
    public void Multi_paragraph_texts_plan_in_seconds_and_sample_in_microseconds()
    {
        var navigator = new Navigator(RealData.Orthographic("en"));

        var sw = Stopwatch.StartNew();
        var lerp = new TextLerp(Source, Target, navigator);
        sw.Stop();
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(60),
            $"planning two ~50-word texts took {sw.Elapsed.TotalSeconds:F1}s");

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
