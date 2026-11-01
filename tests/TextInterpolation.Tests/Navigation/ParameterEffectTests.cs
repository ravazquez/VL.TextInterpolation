using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Every dial must demonstrably change the journey in its documented direction — and a space's
/// walk settings must demonstrably change NOTHING when another space leads by its line.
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

    private static IReadOnlyList<string> Travel(SpaceOptions space, TravelMode mode, string from, string to)
        => new Navigator(new[] { space with { Mode = mode } }).Travel(Route.Between(from, to));

    // The arcs below are hand-made meaning spaces whose words sit closer together than meaning's
    // default MinGap, so their tests allow any step.

    // Walked, the alphabet steps one letter at a time: a geometry where each walk dial decides.
    private static readonly Ordinal Letters = Ordinal.Alphabet("en");

    // ── MaxSteps ────────────────────────────────────────────────────────────────

    [Fact]
    public void MaxSteps_counts_every_step_of_a_walk()
    {
        // MaxSteps is the most steps, the arrival included: at 1 straight to the goal, at 2 through
        // one letter.
        Assert.Equal(new[] { "a", "z" }, Travel(new SpaceOptions(Letters, MaxSteps: 1), new Walk(), "a", "z"));
        Assert.Equal(3, Travel(new SpaceOptions(Letters, MaxSteps: 2), new Walk(), "a", "z").Count);
        Assert.Equal(26, Travel(new SpaceOptions(Letters), new Walk(), "a", "z").Count); // every letter: 25 steps
        foreach (var steps in new[] { 3, 5, 8 })
            Assert.True(Travel(new SpaceOptions(Letters, MaxSteps: steps), new Walk(), "a", "z").Count - 1 <= steps);
    }

    [Fact]
    public void MaxSteps_is_how_many_even_steps_a_journey_takes_along_the_characters()
    {
        string Journey(int steps, string from, string to) => string.Concat(Travel(new SpaceOptions(Letters, MaxSteps: steps), new Gradient(), from, to));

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
            var path = Travel(new SpaceOptions(meaning), new Walk(), from, to);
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
            var path = Travel(new SpaceOptions(sound), new Walk(), from, to);
            Assert.True(path.Count <= 12, $"{from} → {to} wandered: {string.Join(" → ", path)}");
            for (int i = 1; i < path.Count; i++)
                Assert.True(sound.Distance(path[i - 1], path[i]) > 0f, $"{path[i - 1]} → {path[i]} does not move");
        }
    }

    [Fact]
    public void MaxSteps_sets_the_gradient_resolution()
    {
        var space = EvenArc(out var w);
        var coarse = Travel(new SpaceOptions(space, MinGap: 0f, MaxSteps: 2), new Gradient(), w[0], w[^1]);
        var fine = Travel(new SpaceOptions(space, MinGap: 0f, MaxSteps: 24), new Gradient(), w[0], w[^1]);

        Assert.True(coarse.Count <= 3, $"2 steps leave room for one waypoint, got {string.Join(" → ", coarse)}");
        Assert.True(fine.Count >= 8, $"24 steps over 8 candidates must keep them all, got {string.Join(" → ", fine)}");
    }

    // ── MinGap ─────────────────────────────────────────────────────────────────

    [Fact]
    public void MinGap_skips_tiny_walk_steps()
    {
        float twoLetters = 2 * Letters.OneCharacter - 1e-4f;
        var dense = Travel(new SpaceOptions(Letters), new Walk(), "a", "z");
        var sparse = Travel(new SpaceOptions(Letters, MinGap: twoLetters), new Walk(), "a", "z");

        Assert.True(sparse.Count < dense.Count,
            $"MinGap should thin the path: {dense.Count} vs {sparse.Count}");

        // Every hop (except the always-allowed final arrival) honors the minimum.
        for (int i = 1; i < sparse.Count - 1; i++)
            Assert.True(Letters.Distance(sparse[i - 1], sparse[i]) >= twoLetters,
                $"undersized hop {sparse[i - 1]} → {sparse[i]}");
    }

    // ── Drift (Walk): permission to lose ground toward the goal ─────────────────

    [Fact]
    public void Walk_drift_unlocks_a_valley_route()
    {
        // The smooth route runs through "valley", which is FARTHER from the goal than the start
        // is (a ground-losing step). A small Drift forbids it, so the walk leaps; a large one takes
        // it (three even steps cost less than a leap).
        var v = new WordVectors();
        v.Add("start", "en", new[] { 1f, 0f, 0f });
        v.Add("valley", "en", new[] { 0.55f, -0.1f, 0.83f });
        v.Add("rise", "en", new[] { -0.05f, 0.6f, 0.798f });
        v.Add("goal", "en", new[] { 0f, 1f, 0f });
        var space = new Semantic(v, buildIndex: false);

        var strict = Travel(new SpaceOptions(space), new Walk(Drift: 0.02f), "start", "goal");
        var loose = Travel(new SpaceOptions(space), new Walk(Drift: 0.30f), "start", "goal");

        Assert.DoesNotContain("valley", strict);             // valley rejected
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

        var strict = Travel(new SpaceOptions(space, MinGap: 0f, MaxSteps: 2), new Gradient(Drift: 0f), "a", "b");
        var wide = Travel(new SpaceOptions(space, MinGap: 0f, MaxSteps: 2), new Gradient(Drift: 1.0f), "a", "b");

        Assert.Equal(new[] { "a", "online", "b" }, strict);
        Assert.Equal(new[] { "a", "smooth", "b" }, wide);
    }

    // ── PathsExplored: invariants at every setting; effect proven on real data ────────

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(32)]
    public void Any_number_of_paths_explored_keeps_the_journey_valid(int paths)
    {
        var space = EvenArc(out var w);
        var path = Travel(new SpaceOptions(space, MinGap: 0f), new Walk(PathsExplored: paths), w[0], w[^1]);

        Assert.Equal(w[0], path[0]);
        Assert.Equal(w[^1], path[^1]);
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Paths_explored_change_walks_on_a_real_vocabulary()
    {
        var space = RealData.LoadSemantic("en");

        var greedy = Travel(new SpaceOptions(space, MinGap: 0.15f), new Walk(PathsExplored: 1), "cat", "moon");
        var wide = Travel(new SpaceOptions(space, MinGap: 0.15f), new Walk(PathsExplored: 32), "cat", "moon");

        Assert.NotEqual(greedy, wide); // over a real vocabulary exploring more paths finds a different (better) route
    }

    // ── Surprise, Variation, Seed: the walk's own preferences, on real sound ─────

    // The English pairs of the evaluation (tools/Evaluation/pairs.tsv): on a dozen pairs, a walk
    // cutting some journeys short and padding others still comes out even.
    private static readonly (string From, string To)[] SoundPairs = File.ReadLines(Path.GetFullPath(Path.Combine(
            RealData.Processed, "..", "..", "..", "tools", "Evaluation", "pairs.tsv")))
        .Select(line => line.Split('\t')).Where(p => p[1] == "en" && p[2] == "en").Select(p => (p[3], p[4])).ToArray();

    private static List<IReadOnlyList<string>> SoundJourneys(Walk walk)
    {
        var sound = RealData.LoadPhonetic("en");
        return SoundPairs.Where(p => sound.LanguagesOf(p.From).Count > 0 && sound.LanguagesOf(p.To).Count > 0)
            .Select(p => Travel(new SpaceOptions(sound), walk, p.From, p.To)).ToList();
    }

    private static int Between(IEnumerable<IReadOnlyList<string>> journeys) => journeys.Sum(j => j.Count - 2);

    private static readonly EditDistance Look = new((a, b) => a == b ? 0f : 1f);

    // How different consecutive words look, on average over the steps before the arrival.
    private static float LookChange(IEnumerable<IReadOnlyList<string>> journeys)
    {
        var changes = journeys.SelectMany(j => Enumerable.Range(0, Math.Max(0, j.Count - 2)).Select(i => Look.Between(j[i], j[i + 1]))).ToList();
        return changes.Count == 0 ? 0f : changes.Average();
    }

    [Fact]
    public void Surprise_steps_to_words_that_look_different_and_keeps_the_journeys_length()
    {
        // In sound, words that sound alike and are written otherwise: shoe → sue → shoo → chute.
        // Surprise makes a look-alike step dearer in proportion to its size, so journeys keep
        // their length; a fixed amount per step cut wet → dry from 7 words to 3.
        var plain = SoundJourneys(new Walk());
        var surprised = SoundJourneys(new Walk(Surprise: 1f));

        Assert.True(LookChange(surprised) > LookChange(plain), $"look change {LookChange(plain):F2} → {LookChange(surprised):F2}");
        Assert.True(Between(surprised) >= 0.9 * Between(plain), $"words between {Between(plain)} → {Between(surprised)}");
    }

    [Fact]
    public void Each_seed_gives_its_own_journey_the_same_every_time_and_only_with_variation()
    {
        var best = SoundJourneys(new Walk());
        Assert.Equal(best, SoundJourneys(new Walk(Seed: 7))); // no Variation: the seed does nothing

        var seeds = Enumerable.Range(1, 4).Select(seed => SoundJourneys(new Walk(Variation: 0.5f, Seed: seed))).ToList();
        Assert.Equal(seeds[0], SoundJourneys(new Walk(Variation: 0.5f, Seed: 1))); // the same every time
        int varied = Enumerable.Range(0, best.Count).Count(i => seeds.Select(s => string.Join(" ", s[i])).Distinct().Count() > 1);
        Assert.True(varied >= best.Count * 2 / 3, $"seeds gave other journeys for {varied} of {best.Count} pairs");
        foreach (var journeys in seeds)
            Assert.True(Between(journeys) >= 0.9 * Between(best), $"words between {Between(best)} → {Between(journeys)}");
    }

    // ── Mode-awareness: a space's walk settings do NOTHING when another leads by its line ──

    [Fact]
    public void A_spaces_walk_settings_do_not_influence_a_journey_another_space_leads_by_its_line()
    {
        var meaning = EvenArc(out var w);
        var spelling = new Orthographic(w);
        IReadOnlyList<string> Led(Walk spellingWalk) => new Navigator(new[]
        {
            new SpaceOptions(meaning, 0.6f, Mode: new Gradient(), MinGap: 0f),
            new SpaceOptions(spelling, 0.4f, Mode: spellingWalk),
        }).Travel(Route.Between(w[0], w[^1]));

        Assert.Equal(Led(new Walk(PathsExplored: 1, Drift: 0f)), Led(new Walk(PathsExplored: 64, Drift: 0.5f, Surprise: 2f, Variation: 1f, Seed: 7)));
    }
}
