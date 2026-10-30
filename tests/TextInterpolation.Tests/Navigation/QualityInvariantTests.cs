using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Quality invariants that make "how good is a journey" measurable, for BOTH travel modes: a path
/// must reach its endpoints, never repeat a word, take bounded steps (smoothness), and — for
/// Gradient — visit waypoints in true progress order. Plus the pacing contract: screen time is
/// proportional to distance traveled, not word count.
/// </summary>
public class QualityInvariantTests
{
    // Words spread along the unit arc — a dense, well-connected meaning line.
    private static Semantic ArcSpace(out string[] words)
    {
        words = new[] { "a0", "a1", "a2", "a3", "a4", "a5", "a6", "a7", "a8", "a9" };
        var v = new WordVectors();
        for (int i = 0; i < words.Length; i++)
        {
            double angle = i * 10 * Math.PI / 180; // 0°..90°
            v.Add(words[i], "en", new[] { (float)Math.Cos(angle), (float)Math.Sin(angle) });
        }
        return new Semantic(v, buildIndex: false);
    }

    [Fact]
    public void A_gradient_reaches_its_endpoints_without_repeats_and_in_small_steps()
    {
        var space = ArcSpace(out var words);
        var nav = new Navigator(new[] { new SpaceOptions(space, MinStep: 0f) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));

        var path = nav.Travel(Route.Between(words[0], words[^1]));

        Assert.Equal(words[0], path[0]);
        Assert.Equal(words[^1], path[^1]);
        Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.True(path.Count >= 4, $"expected a real bridge, got: {string.Join(" → ", path)}");

        // Smoothness: every hop is a small move in the space (the whole span is 0.5 here).
        for (int i = 1; i < path.Count; i++)
            Assert.True(space.Distance(path[i - 1], path[i]) <= 0.06f, $"big jump {path[i - 1]} → {path[i]}");
    }

    [Fact]
    public void A_walk_reaches_its_endpoints_without_repeats_and_in_small_steps()
    {
        // Walked, the alphabet steps one letter at a time — the smallest steps it has.
        var letters = Ordinal.Alphabet("en");
        var nav = new Navigator(letters, new NavigatorOptions(Mode: TravelMode.Walk));

        var path = nav.Travel(Route.Between("c", "q"));

        Assert.Equal("c", path[0]);
        Assert.Equal("q", path[^1]);
        Assert.Equal(path.Count, path.Distinct(StringComparer.Ordinal).Count());
        for (int i = 1; i < path.Count; i++)
            Assert.True(letters.Distance(path[i - 1], path[i]) <= letters.OneCharacter + 1e-5f, $"big jump {path[i - 1]} → {path[i]}");
    }

    [Fact]
    public void Gradient_waypoints_come_in_true_progress_order()
    {
        var space = ArcSpace(out var words);
        var nav = new Navigator(new[] { new SpaceOptions(space, MinStep: 0f) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));

        var path = nav.Travel(Route.Between(words[0], words[^1]));

        // The arc words are named in order — the path indices must be strictly increasing.
        var indices = path.Select(w => Array.IndexOf(words, w)).ToList();
        for (int i = 1; i < indices.Count; i++)
            Assert.True(indices[i] > indices[i - 1],
                $"out of order: {string.Join(" → ", path)}");
    }

    [Fact]
    public void Sampling_spends_progress_proportionally_to_distance()
    {
        // Three words: ice→cold is a tiny step (18°), cold→hot a big one (72°). With
        // distance-weighted pacing, "hot" must take over well before the uniform 0.75 mark.
        var v = new WordVectors();
        v.Add("ice", "en", new[] { 1f, 0f });
        v.Add("cold", "en", new[] { (float)Math.Cos(18 * Math.PI / 180), (float)Math.Sin(18 * Math.PI / 180) });
        v.Add("hot", "en", new[] { 0f, 1f });
        var nav = new Navigator(new[] { new SpaceOptions(new Semantic(v, buildIndex: false), MinStep: 0f) }, null,
            new NavigatorOptions(Mode: TravelMode.Gradient)); // ice → cold is closer than meaning's default MinStep

        var lerp = new TextLerp("ice", "hot", nav);
        Assert.Equal("ice", lerp.Sample(0f).Text);
        Assert.Equal("hot", lerp.Sample(1f).Text);

        // Uniform pacing would still show "cold" at 0.6 (switch at 0.75); weighted switches ~0.53.
        Assert.Equal("hot", lerp.Sample(0.6f).Text);
        // And the tiny ice→cold step means "cold" arrives almost immediately.
        Assert.Equal("cold", lerp.Sample(0.1f).Text);
    }
}
