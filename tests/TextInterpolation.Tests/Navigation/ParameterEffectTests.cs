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

    private const TravelMode Walk = TravelMode.Walk;
    private const TravelMode Gradient = TravelMode.Gradient;

    private static IReadOnlyList<string> Travel(SpaceOptions space, TravelMode mode, string from, string to, NavigatorOptions? options = null)
        => new Navigator(new[] { space with { Mode = mode } }, options).Travel(Route.Between(from, to));

    // The arcs below are hand-made meaning spaces whose words sit closer together than meaning's
    // default MinStep, so their tests allow any step.

    // Walked, the alphabet steps one letter at a time: a geometry where each walk dial decides.
    private static readonly Ordinal Letters = Ordinal.Alphabet("en");

    // ── MaxSteps ────────────────────────────────────────────────────────────────

    [Fact]
    public void MaxSteps_counts_every_step_of_a_walk()
    {
        // MaxSteps is the most steps, the arrival included: at 1 straight to the goal, at 2 through
        // one letter.
        Assert.Equal(new[] { "a", "z" }, Travel(new SpaceOptions(Letters, MaxSteps: 1), Walk, "a", "z"));
        Assert.Equal(3, Travel(new SpaceOptions(Letters, MaxSteps: 2), Walk, "a", "z").Count);
        Assert.Equal(26, Travel(new SpaceOptions(Letters), Walk, "a", "z").Count); // every letter: 25 steps
        foreach (var steps in new[] { 3, 5, 8 })
            Assert.True(Travel(new SpaceOptions(Letters, MaxSteps: steps), Walk, "a", "z").Count - 1 <= steps);
    }

    [Fact]
    public void MaxSteps_is_how_many_even_steps_a_journey_takes_along_the_characters()
    {
        string Journey(int steps, string from, string to) => string.Concat(Travel(new SpaceOptions(Letters, MaxSteps: steps), Gradient, from, to));

        Assert.Equal("abcdefghijklmnopqrstuvwxyz", Journey(25, "a", "z")); // 25 steps of one letter
        Assert.Equal("afkpuz", Journey(5, "a", "z"));        // 5 steps of five letters
        Assert.Equal("az", Journey(1, "a", "z"));            // 1 step: straight there
        Assert.Equal("cdefg", Journey(25, "c", "g"));        // never more steps than letters
        var back = Journey(5, "y", "b");                     // the other way just the same
        Assert.Equal(6, back.Length);
        Assert.Equal('y', back[0]);
        Assert.Equal('b', back[^1]);
    }

    // ── Never straight to the goal ──────────────────────────────────────────────

    [Fact]
    public void A_walk_never_leaps_from_the_start_onto_the_goal()
    {
        // In meaning, dog is one of cat's own neighbors — the walk still journeys through a word.
        var meaning = RealData.LoadSemantic("en");
        foreach (var (from, to) in new[] { ("cat", "dog"), ("king", "queen"), ("black", "white"), ("house", "home") })
        {
            var path = Travel(new SpaceOptions(meaning), Walk, from, to);
            Assert.True(path.Count >= 3, $"{from} → {to} leapt: {string.Join(" → ", path)}");
        }
    }

    [Fact]
    public void A_walk_arrives_without_wandering_and_never_steps_in_place()
    {
        // In sound the goal is rarely among a word's proposed neighbors (dog is not among dag's
        // nearest 24), yet the walk arrives as soon as stepping onto it is worth the step instead
        // of wandering until its steps run out — and homophones (rain, reign) are no step at all.
        var sound = RealData.LoadPhonetic("en");
        foreach (var (from, to) in new[] { ("love", "hate"), ("hand", "foot"), ("rain", "snow"), ("cat", "dog") })
        {
            var path = Travel(new SpaceOptions(sound), Walk, from, to);
            Assert.True(path.Count <= 12, $"{from} → {to} wandered: {string.Join(" → ", path)}");
            for (int i = 1; i < path.Count; i++)
                Assert.True(sound.Distance(path[i - 1], path[i]) > 0f, $"{path[i - 1]} → {path[i]} does not move");
        }
    }

    [Fact]
    public void MaxSteps_sets_the_gradient_resolution()
    {
        var space = EvenArc(out var w);
        var coarse = Travel(new SpaceOptions(space, MinStep: 0f, MaxSteps: 2), Gradient, w[0], w[^1]);
        var fine = Travel(new SpaceOptions(space, MinStep: 0f, MaxSteps: 24), Gradient, w[0], w[^1]);

        Assert.True(coarse.Count <= 3, $"2 steps leave room for one waypoint, got {string.Join(" → ", coarse)}");
        Assert.True(fine.Count >= 8, $"24 steps over 8 candidates must keep them all, got {string.Join(" → ", fine)}");
    }

    // ── MinStep ─────────────────────────────────────────────────────────────────

    [Fact]
    public void MinStep_skips_tiny_walk_steps()
    {
        float twoLetters = 2 * Letters.OneCharacter - 1e-4f;
        var dense = Travel(new SpaceOptions(Letters), Walk, "a", "z");
        var sparse = Travel(new SpaceOptions(Letters, MinStep: twoLetters), Walk, "a", "z");

        Assert.True(sparse.Count < dense.Count,
            $"MinStep should thin the path: {dense.Count} vs {sparse.Count}");

        // Every hop (except the always-allowed final arrival) honours the minimum.
        for (int i = 1; i < sparse.Count - 1; i++)
            Assert.True(Letters.Distance(sparse[i - 1], sparse[i]) >= twoLetters,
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

        var strict = Travel(new SpaceOptions(space), Walk, "start", "goal", new NavigatorOptions(Drift: 0.02f, CandidatesPerStep: 2));
        var loose = Travel(new SpaceOptions(space), Walk, "start", "goal", new NavigatorOptions(Drift: 0.30f, CandidatesPerStep: 2));

        Assert.Equal(new[] { "start", "goal" }, strict);   // valley rejected → direct only
        Assert.Contains("valley", loose);                   // drift admits the smoother detour
        Assert.Contains("rise", loose);
    }

    // ── Drift (Gradient): pool width around the most on-line word ───────────────

    [Fact]
    public void Gradient_drift_trades_online_ness_for_smoothness()
    {
        // Two candidates around the one waypoint place (MaxSteps 2: halfway): "online" sits closest
        // to the A→B line but lopsided (a short hop from the start, then a long leap); "smooth" sits further off-line but makes
        // the straighter END-TO-END chain (two even steps, shorter total). Drift 0 must take
        // "online"; a wide Drift admits "smooth" into the pool, where the straighter chain wins.
        var v = new WordVectors();
        v.Add("a", "en", new[] { 1f, 0f, 0f });
        v.Add("online", "en", new[] { 0.65f, 0.35f, 0f });
        v.Add("smooth", "en", new[] { 0.75f, 0.75f, 0.2f });
        v.Add("b", "en", new[] { 0f, 1f, 0f });
        var space = new Semantic(v, buildIndex: false);

        var strict = Travel(new SpaceOptions(space, MinStep: 0f, MaxSteps: 2), Gradient, "a", "b", new NavigatorOptions(Drift: 0f));
        var wide = Travel(new SpaceOptions(space, MinStep: 0f, MaxSteps: 2), Gradient, "a", "b", new NavigatorOptions(Drift: 1.0f));

        Assert.Equal(new[] { "a", "online", "b" }, strict);
        Assert.Equal(new[] { "a", "smooth", "b" }, wide);
    }

    // ── CandidatesPerStep: the walk's connectivity ────────────────────────────────

    [Fact]
    public void CandidatesPerStep_shapes_the_walk_graph()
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

        var starved = Travel(new SpaceOptions(space, MinStep: 0f), Walk, "w0", "w8", new NavigatorOptions(CandidatesPerStep: 1));
        var connected = Travel(new SpaceOptions(space, MinStep: 0f), Walk, "w0", "w8", new NavigatorOptions(CandidatesPerStep: 8));

        Assert.True(starved.Count <= 3, $"1 proposal should starve the walk, got {string.Join(" → ", starved)}");
        Assert.True(connected.Count >= 6, $"8 proposals should chain through, got {string.Join(" → ", connected)}");
    }

    // ── PathsExplored: invariants at every setting; effect proven on real data ────────

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(32)]
    public void Any_number_of_paths_explored_keeps_the_journey_valid(int paths)
    {
        var space = EvenArc(out var w);
        var path = Travel(new SpaceOptions(space, MinStep: 0f), Walk, w[0], w[^1], new NavigatorOptions(PathsExplored: paths));

        Assert.Equal(w[0], path[0]);
        Assert.Equal(w[^1], path[^1]);
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Paths_explored_change_walks_on_a_real_vocabulary()
    {
        var space = RealData.LoadSemantic("en");

        var greedy = Travel(new SpaceOptions(space, MinStep: 0.15f), Walk, "cat", "moon", new NavigatorOptions(PathsExplored: 1));
        var wide = Travel(new SpaceOptions(space, MinStep: 0.15f), Walk, "cat", "moon", new NavigatorOptions(PathsExplored: 32));

        Assert.NotEqual(greedy, wide); // over a real vocabulary exploring more paths finds a different (better) route
    }

    // ── Mode-awareness: Walk-only dials must do NOTHING in Gradient ──────────────

    [Fact]
    public void Walk_only_dials_do_not_influence_gradient()
    {
        var space = EvenArc(out var w);
        var a = Travel(new SpaceOptions(space, MinStep: 0f), Gradient, w[0], w[^1], new NavigatorOptions(PathsExplored: 1, CandidatesPerStep: 2));
        var b = Travel(new SpaceOptions(space, MinStep: 0f), Gradient, w[0], w[^1], new NavigatorOptions(PathsExplored: 64, CandidatesPerStep: 50));

        Assert.Equal(a, b);
    }
}
