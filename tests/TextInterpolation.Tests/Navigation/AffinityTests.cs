using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Semantic;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Affinities (docs/DESIGN.md §4): weighted preferences that re-rank candidates without proposing
/// any. Verified in BOTH travel modes with a forked road: two words sit at the exact same spot in
/// meaning-space, so only the affinity can break the tie.
/// </summary>
public class AffinityTests
{
    // A fork: start → (mid) → goal, where the midpoint exists as a short word AND a long word
    // with IDENTICAL vectors. Distance cannot tell them apart; brevity can.
    private static SemanticSpace ForkSpace()
    {
        var mid = new[] { 0.7071f, 0.7071f };
        var v = new WordVectors();
        v.Add("start", new[] { 1f, 0f });
        v.Add("go", (float[])mid.Clone());
        v.Add("gooooooooo", (float[])mid.Clone());
        v.Add("goal", new[] { 0f, 1f });
        return new SemanticSpace(v, buildIndex: false);
    }

    private static Navigator WithBrevity(TravelMode mode) => new(
        new[] { new WeightedSpace(ForkSpace(), 1f) },
        new[] { new WeightedAffinity(new BrevityAffinity(), 1f) },
        new NavigatorOptions(Mode: mode));

    [Theory]
    [InlineData(TravelMode.Walk)]
    [InlineData(TravelMode.Gradient)]
    public void Brevity_breaks_the_tie_toward_the_shorter_word(TravelMode mode)
    {
        var path = WithBrevity(mode).Travel(Route.Between("start", "goal"));

        Assert.Contains("go", path);
        Assert.DoesNotContain("gooooooooo", path);
    }

    [Fact]
    public void Affinity_weight_zero_is_no_affinity()
    {
        // With weight 0 the penalty is multiplied away — the affinity must not influence scores.
        var nav = new Navigator(
            new[] { new WeightedSpace(ForkSpace(), 1f) },
            new[] { new WeightedAffinity(new BrevityAffinity(), 0f) },
            new NavigatorOptions(Mode: TravelMode.Walk));

        var path = nav.Travel(Route.Between("start", "goal"));

        // Still a valid journey through the fork — just no brevity guarantee.
        Assert.Equal("start", path[0]);
        Assert.Equal("goal", path[^1]);
        Assert.True(path.Contains("go") || path.Contains("gooooooooo"));
    }

    [Fact]
    public void Brevity_penalty_grows_with_length()
    {
        var brevity = new BrevityAffinity(scale: 10f);
        Assert.True(brevity.Penalty("go") < brevity.Penalty("gondola"));
        Assert.Equal(1f, brevity.Penalty("a-very-long-word-indeed"));
    }
}
