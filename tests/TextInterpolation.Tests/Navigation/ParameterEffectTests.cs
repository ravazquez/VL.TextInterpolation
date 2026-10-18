using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Every dial must demonstrably change the journey in its documented direction — and the
/// Walk-only dials must demonstrably change NOTHING in Gradient (mode-awareness as a test).
/// One test per parameter, each built on a geometry where the dial is the deciding factor.
/// </summary>
public class ParameterEffectTests
{
    // Ten words evenly along the unit arc 0°..90°.
    private static Semantic EvenArc(out string[] words)
    {
        words = Enumerable.Range(0, 10).Select(i => $"a{i}").ToArray();
        var v = new WordVectors();
        for (int i = 0; i < 10; i++)
        {
            double angle = i * 10 * Math.PI / 180;
            v.Add($"a{i}", "en", new[] { (float)Math.Cos(angle), (float)Math.Sin(angle), 0f });
        }
        return new Semantic(v, buildIndex: false);
    }

    private static IReadOnlyList<string> Travel(ISpace space, NavigatorOptions options, string from, string to)
        => new Navigator(space, options).Travel(Route.Between(from, to));

    // ── Stride ──────────────────────────────────────────────────────────────────

    [Fact]
    public void A_short_stride_takes_small_steps_and_a_long_stride_leaps()
    {
        var space = EvenArc(out var w);
        var shortStride = Travel(space, new NavigatorOptions(Stride: 0.05f), w[0], w[^1]);
        var longStride = Travel(space, new NavigatorOptions(Stride: 2f), w[0], w[^1]);

        Assert.True(shortStride.Count > longStride.Count,
            $"short: {string.Join(" → ", shortStride)}; long: {string.Join(" → ", longStride)}");
        Assert.Equal(w, shortStride); // every word along the arc, one step at a time
        Assert.True(LongestStep(space, longStride) > LongestStep(space, shortStride));
    }

    private static float LongestStep(ISpace space, IReadOnlyList<string> path)
        => path.Zip(path.Skip(1), space.Distance).Max();

    // ── StepBudget ──────────────────────────────────────────────────────────────

    [Fact]
    public void StepBudget_caps_the_walk()
    {
        var space = EvenArc(out var w);
        var tight = Travel(space, new NavigatorOptions(Stride: 0.13f, StepBudget: 1), w[0], w[^1]);
        var roomy = Travel(space, new NavigatorOptions(Stride: 0.13f, StepBudget: 24), w[0], w[^1]);

        Assert.Equal(3, tight.Count);            // one step through a word, then the arrival
        Assert.True(roomy.Count >= 6, $"expected a long crawl, got {string.Join(" → ", roomy)}");
    }

    // ── Never straight to the goal ──────────────────────────────────────────────

    [Fact]
    public void A_walk_never_leaps_from_the_start_onto_the_goal()
    {
        // In meaning, dog is one of cat's own neighbors — the walk still journeys through a word.
        var meaning = RealData.LoadSemantic("en");
        foreach (var (from, to) in new[] { ("cat", "dog"), ("king", "queen"), ("black", "white"), ("house", "home") })
        {
            var path = Travel(meaning, new NavigatorOptions(), from, to);
            Assert.True(path.Count >= 3, $"{from} → {to} leapt: {string.Join(" → ", path)}");
        }
    }

    [Fact]
    public void A_walk_arrives_without_wandering_and_never_steps_in_place()
    {
        // In sound the goal is rarely among a word's proposed neighbors (dog is not among dag's
        // nearest 24), yet the walk arrives as soon as stepping onto it is worth the step instead
        // of wandering its whole step budget — and homophones (rain, reign) are no step at all.
        var sound = RealData.LoadPhonetic("en");
        foreach (var (from, to) in new[] { ("love", "hate"), ("hand", "foot"), ("rain", "snow"), ("cat", "dog") })
        {
            var path = Travel(sound, new NavigatorOptions(), from, to);
            Assert.True(path.Count <= 12, $"{from} → {to} wandered: {string.Join(" → ", path)}");
            for (int i = 1; i < path.Count; i++)
                Assert.True(sound.Distance(path[i - 1], path[i]) > 0f, $"{path[i - 1]} → {path[i]} does not move");
        }
    }

    [Fact]
    public void StepBudget_sets_the_gradient_resolution()
    {
        var space = EvenArc(out var w);
        var coarse = Travel(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 2), w[0], w[^1]);
        var fine = Travel(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 24), w[0], w[^1]);

        Assert.True(coarse.Count <= 4, $"2 segments must yield ≤2 waypoints, got {string.Join(" → ", coarse)}");
        Assert.True(fine.Count >= 8, $"24 segments over 8 candidates must keep them all, got {string.Join(" → ", fine)}");
    }

    // ── MinStep ─────────────────────────────────────────────────────────────────

    [Fact]
    public void MinStep_skips_tiny_walk_steps()
    {
        var space = EvenArc(out var w);
        var dense = Travel(space, new NavigatorOptions(Stride: 0.13f), w[0], w[^1]);
        var sparse = Travel(space, new NavigatorOptions(Stride: 0.13f, MinStep: 0.02f), w[0], w[^1]);

        Assert.True(sparse.Count < dense.Count,
            $"MinStep should thin the path: {dense.Count} vs {sparse.Count}");

        // Every hop (except the always-allowed final arrival) honours the minimum.
        for (int i = 1; i < sparse.Count - 1; i++)
            Assert.True(space.Distance(sparse[i - 1], sparse[i]) >= 0.02f - 1e-4f,
                $"undersized hop {sparse[i - 1]} → {sparse[i]}");
    }

    // ── Drift (Walk): permission to lose ground toward the goal ─────────────────

    [Fact]
    public void Walk_drift_unlocks_a_valley_route()
    {
        // The scenic route runs through "valley", which is FARTHER from the goal than the start
        // is (a ground-losing step). Low drift forbids it; high drift takes it (it is much
        // smoother overall than the direct leap).
        var v = new WordVectors();
        v.Add("start", "en", new[] { 1f, 0f, 0f });
        v.Add("valley", "en", new[] { 0.55f, -0.1f, 0.83f });
        v.Add("rise", "en", new[] { -0.05f, 0.6f, 0.798f });
        v.Add("goal", "en", new[] { 0f, 1f, 0f });
        var space = new Semantic(v, buildIndex: false);

        var strict = Travel(space, new NavigatorOptions(Drift: 0.02f, ProposalsPerStep: 2), "start", "goal");
        var loose = Travel(space, new NavigatorOptions(Drift: 0.30f, ProposalsPerStep: 2), "start", "goal");

        Assert.Equal(new[] { "start", "goal" }, strict);   // valley rejected → direct only
        Assert.Contains("valley", loose);                   // drift admits the smoother detour
        Assert.Contains("rise", loose);
    }

    // ── Drift (Gradient): pool width around the most on-line word ───────────────

    [Fact]
    public void Gradient_drift_trades_online_ness_for_smoothness()
    {
        // Two candidates in the same segment: "online" sits closest to the A→B line but lopsided
        // (a tiny hop from the start, then one big leap); "smooth" sits further off-line but makes
        // the straighter END-TO-END chain (two even steps, shorter total). Drift 0 must take
        // "online"; a wide Drift admits "smooth" into the pool, where the straighter chain wins.
        var v = new WordVectors();
        v.Add("a", "en", new[] { 1f, 0f, 0f });
        v.Add("online", "en", new[] { 0.75f, 0.25f, 0f });
        v.Add("smooth", "en", new[] { 0.75f, 0.75f, 0.2f });
        v.Add("b", "en", new[] { 0f, 1f, 0f });
        var space = new Semantic(v, buildIndex: false);

        var strict = Travel(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 1, Drift: 0f), "a", "b");
        var wide = Travel(space, new NavigatorOptions(Mode: TravelMode.Gradient, StepBudget: 1, Drift: 1.0f), "a", "b");

        Assert.Equal(new[] { "a", "online", "b" }, strict);
        Assert.Equal(new[] { "a", "smooth", "b" }, wide);
    }

    // ── ProposalsPerStep: the walk's connectivity ────────────────────────────────

    [Fact]
    public void ProposalsPerStep_shapes_the_walk_graph()
    {
        // Gaps grow along the arc, so each word's single nearest neighbor is its predecessor:
        // with 1 proposal per step the walk dead-ends immediately; with more, it chains through.
        int[] angles = { 0, 4, 10, 18, 28, 40, 54, 70, 88 };
        var v = new WordVectors();
        for (int i = 0; i < angles.Length; i++)
        {
            double a = angles[i] * Math.PI / 180;
            v.Add($"w{i}", "en", new[] { (float)Math.Cos(a), (float)Math.Sin(a), 0f });
        }
        var space = new Semantic(v, buildIndex: false);

        var starved = Travel(space, new NavigatorOptions(Stride: 0.13f, ProposalsPerStep: 1), "w0", "w8");
        var connected = Travel(space, new NavigatorOptions(Stride: 0.13f, ProposalsPerStep: 8), "w0", "w8");

        Assert.True(starved.Count <= 3, $"1 proposal should starve the walk, got {string.Join(" → ", starved)}");
        Assert.True(connected.Count >= 6, $"8 proposals should chain through, got {string.Join(" → ", connected)}");
    }

    // ── BeamWidth: invariants at every width; effect proven on real data ────────

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(32)]
    public void Any_beam_width_keeps_the_journey_valid(int beam)
    {
        var space = EvenArc(out var w);
        var path = Travel(space, new NavigatorOptions(Stride: 0.13f, BeamWidth: beam), w[0], w[^1]);

        Assert.Equal(w[0], path[0]);
        Assert.Equal(w[^1], path[^1]);
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Beam_width_changes_walks_on_a_real_vocabulary()
    {
        var space = RealData.LoadSemantic("en");

        var greedy = Travel(space, new NavigatorOptions(BeamWidth: 1, MinStep: 0.15f), "cat", "moon");
        var wide = Travel(space, new NavigatorOptions(BeamWidth: 32, MinStep: 0.15f), "cat", "moon");

        Assert.NotEqual(greedy, wide); // over a real vocabulary a wider beam finds a different (better) route
    }

    // ── Mode-awareness: Walk-only dials must do NOTHING in Gradient ──────────────

    [Fact]
    public void Walk_only_dials_do_not_influence_gradient()
    {
        var space = EvenArc(out var w);
        var a = Travel(space, new NavigatorOptions(Mode: TravelMode.Gradient,
            Stride: 0.6f, BeamWidth: 1, ProposalsPerStep: 2), w[0], w[^1]);
        var b = Travel(space, new NavigatorOptions(Mode: TravelMode.Gradient,
            Stride: 0.058f, BeamWidth: 64, ProposalsPerStep: 50), w[0], w[^1]);

        Assert.Equal(a, b);
    }
}
