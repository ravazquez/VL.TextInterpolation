using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Affinities (docs/DESIGN.md §4): weighted preferences that re-rank candidates without proposing
/// any — each named after the quality it measures, with a Value saying where on it you want to
/// be. Verified in BOTH travel modes with a forked road: two words sit at the exact same spot in
/// meaning-space, so only the affinity can break the tie.
/// </summary>
public class AffinityTests
{
    // A fork: start → (mid) → goal, where the midpoint exists as a short word AND a long word
    // with IDENTICAL vectors. Distance cannot tell them apart; length can.
    private static Semantic ForkSpace()
    {
        var mid = new[] { 0.7071f, 0.7071f };
        var v = new WordVectors();
        v.Add("start", "en", new[] { 1f, 0f });
        v.Add("go", "en", (float[])mid.Clone());
        v.Add("gooooooooo", "en", (float[])mid.Clone());
        v.Add("goal", "en", new[] { 0f, 1f });
        return new Semantic(v, buildIndex: false);
    }

    private static Navigator WithLength(int value, TravelMode mode) => new(
        new[] { new WeightedSpace(ForkSpace(), 1f) },
        new[] { new WeightedAffinity(new Length(value), 1f) },
        new NavigatorOptions(Mode: mode));

    [Theory]
    [InlineData(TravelMode.Walk)]
    [InlineData(TravelMode.Gradient)]
    public void A_short_length_breaks_the_tie_toward_the_shorter_word(TravelMode mode)
    {
        var path = WithLength(2, mode).Travel(Route.Between("start", "goal"));

        Assert.Contains("go", path);
        Assert.DoesNotContain("gooooooooo", path);
    }

    [Theory]
    [InlineData(TravelMode.Walk)]
    [InlineData(TravelMode.Gradient)]
    public void A_long_length_breaks_the_tie_toward_the_longer_word(TravelMode mode)
    {
        var path = WithLength(10, mode).Travel(Route.Between("start", "goal"));

        Assert.Contains("gooooooooo", path);
        Assert.DoesNotContain("go", path);
    }

    [Fact]
    public void Affinity_weight_zero_is_no_affinity()
    {
        // With weight 0 the penalty is multiplied away — the affinity must not influence scores.
        var nav = new Navigator(
            new[] { new WeightedSpace(ForkSpace(), 1f) },
            new[] { new WeightedAffinity(new Length(2), 0f) },
            new NavigatorOptions(Mode: TravelMode.Walk));

        var path = nav.Travel(Route.Between("start", "goal"));

        // Still a valid journey through the fork — just no length guarantee.
        Assert.Equal("start", path[0]);
        Assert.Equal("goal", path[^1]);
        Assert.True(path.Contains("go") || path.Contains("gooooooooo"));
    }

    [Fact]
    public void Length_penalty_is_how_far_a_word_is_from_the_value()
    {
        var length = new Length(5);
        Assert.Equal(0f, length.Penalty("piano"));
        Assert.True(length.Penalty("pianos") < length.Penalty("go"));
        Assert.True(length.Penalty("a-very-long-word-indeed") > 0.7f);
        Assert.Equal(0f, new Length(2).Penalty("🐱🐶")); // letters are visible characters
        Assert.Equal(1, new Length(0).Value);           // at least one letter
    }

    // ── Rarity: the register dial ──

    // A fork where the two identical-vector midpoints differ only in frequency rank.
    private static Semantic RegisterForkSpace()
    {
        var mid = new[] { 0.7071f, 0.7071f };
        var v = new WordVectors();
        v.Add("start", "en", new[] { 1f, 0f });
        v.Add("plain", "en", (float[])mid.Clone());
        v.Add("arcane", "en", (float[])mid.Clone());
        v.Add("goal", "en", new[] { 0f, 1f });
        return new Semantic(v, buildIndex: false);
    }

    private static readonly string[] RankedWords = { "plain", "start", "goal", "arcane" };

    [Theory]
    [InlineData(TravelMode.Walk)]
    [InlineData(TravelMode.Gradient)]
    public void Rarity_zero_picks_the_everyday_fork(TravelMode mode)
    {
        var nav = new Navigator(
            new[] { new WeightedSpace(RegisterForkSpace(), 1f) },
            new[] { new WeightedAffinity(new Rarity(RankedWords, value: 0f), 1f) },
            new NavigatorOptions(Mode: mode));

        var path = nav.Travel(Route.Between("start", "goal"));
        Assert.Contains("plain", path);
        Assert.DoesNotContain("arcane", path);
    }

    [Theory]
    [InlineData(TravelMode.Walk)]
    [InlineData(TravelMode.Gradient)]
    public void Rarity_one_picks_the_rare_fork(TravelMode mode)
    {
        var nav = new Navigator(
            new[] { new WeightedSpace(RegisterForkSpace(), 1f) },
            new[] { new WeightedAffinity(new Rarity(RankedWords, value: 1f), 1f) },
            new NavigatorOptions(Mode: mode));

        var path = nav.Travel(Route.Between("start", "goal"));
        Assert.Contains("arcane", path);
        Assert.DoesNotContain("plain", path);
    }

    [Fact]
    public void Rarity_is_rank_ordered_and_unknown_words_are_rarest()
    {
        var everyday = new Rarity(new[] { "the", "cat", "gondola" }, value: 0f);
        Assert.True(everyday.Penalty("the") < everyday.Penalty("cat"));
        Assert.True(everyday.Penalty("cat") < everyday.Penalty("gondola"));
        Assert.Equal(1f, everyday.Penalty("zzyzx")); // off the list = maximally rare

        var rare = new Rarity(new[] { "the", "cat", "gondola" }, value: 1f);
        Assert.Equal(0f, rare.Penalty("zzyzx"));
        Assert.True(rare.Penalty("gondola") < rare.Penalty("the"));
    }

    [Fact]
    public void A_middle_value_prefers_words_in_between()
    {
        var words = Enumerable.Range(0, 1000).Select(i => $"w{i}").ToArray();
        var middle = new Rarity(words, value: 0.5f);
        Assert.True(middle.Penalty("w30") < middle.Penalty("w0"));   // log-rank ≈ 0.5 sits near rank 30
        Assert.True(middle.Penalty("w30") < middle.Penalty("w999"));
    }

    [Fact]
    public void Frequency_lists_combine_symmetrically()
    {
        // "gift" is common in one list, rare in the other: judged by whichever rarity fits best,
        // whatever order the lists are loaded in.
        var dir = Path.Combine(Path.GetTempPath(), "rarity-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var first = Path.Combine(dir, "a.txt");
            var second = Path.Combine(dir, "b.txt");
            File.WriteAllLines(first, new[] { "gift 900", "house 800" }.Concat(Enumerable.Range(0, 50).Select(i => $"x{i} 1")));
            File.WriteAllLines(second, Enumerable.Range(0, 50).Select(i => $"y{i} 1").Append("gift 1"));

            foreach (var value in new[] { 0f, 1f })
            {
                var forward = Rarity.Load(new[] { first, second }.Ps(), value);
                var reversed = Rarity.Load(new[] { second, first }.Ps(), value);
                foreach (var word in new[] { "gift", "house", "x10", "y10", "zzyzx" })
                    Assert.Equal(forward.Penalty(word), reversed.Penalty(word));
            }
            Assert.Equal(0f, Rarity.Load(new[] { first, second }.Ps(), 0f).Penalty("gift")); // common in the first list
            Assert.Throws<FileNotFoundException>(() => Rarity.Load(Path.Combine(dir, "missing.txt").P1()));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
