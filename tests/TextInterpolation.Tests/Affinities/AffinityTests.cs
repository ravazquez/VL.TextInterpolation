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
    private static readonly string[] NoLanguages = Array.Empty<string>();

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
        Assert.Equal(0f, length.Penalty("piano", NoLanguages));
        Assert.True(length.Penalty("pianos", NoLanguages) < length.Penalty("go", NoLanguages));
        Assert.True(length.Penalty("a-very-long-word-indeed", NoLanguages) > 0.7f);
        Assert.Equal(0f, new Length(2).Penalty("🐱🐶", NoLanguages)); // letters are visible characters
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
            new[] { new WeightedAffinity(new Rarity("en", RankedWords, value: 0f), 1f) },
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
            new[] { new WeightedAffinity(new Rarity("en", RankedWords, value: 1f), 1f) },
            new NavigatorOptions(Mode: mode));

        var path = nav.Travel(Route.Between("start", "goal"));
        Assert.Contains("arcane", path);
        Assert.DoesNotContain("plain", path);
    }

    [Fact]
    public void Rarity_is_rank_ordered_and_unknown_words_are_rarest()
    {
        var everyday = new Rarity("en", new[] { "the", "cat", "gondola" }, value: 0f);
        Assert.True(everyday.Penalty("the", NoLanguages) < everyday.Penalty("cat", NoLanguages));
        Assert.True(everyday.Penalty("cat", NoLanguages) < everyday.Penalty("gondola", NoLanguages));
        Assert.Equal(1f, everyday.Penalty("zzyzx", NoLanguages)); // off the list = maximally rare

        var rare = new Rarity("en", new[] { "the", "cat", "gondola" }, value: 1f);
        Assert.Equal(0f, rare.Penalty("zzyzx", NoLanguages));
        Assert.True(rare.Penalty("gondola", NoLanguages) < rare.Penalty("the", NoLanguages));
    }

    [Fact]
    public void A_middle_value_prefers_words_in_between()
    {
        var words = Enumerable.Range(0, 1000).Select(i => $"w{i}").ToArray();
        var middle = new Rarity("en", words, value: 0.5f);
        Assert.True(middle.Penalty("w30", NoLanguages) < middle.Penalty("w0", NoLanguages));   // log-rank ≈ 0.5 sits near rank 30
        Assert.True(middle.Penalty("w30", NoLanguages) < middle.Penalty("w999", NoLanguages));
    }

    [Fact]
    public void Rarity_packs_combine_symmetrically()
    {
        // Real packs: "gift" is ranked in English and in German (Gift = poison) — judged by
        // whichever rarity fits best, whatever order the packs are loaded in.
        var en = RealData.RarityPackPath("en");
        var de = RealData.RarityPackPath("de");
        RealData.Require(File.Exists(en) && File.Exists(de), "en/de rarity packs not built");

        foreach (var value in new[] { 0f, 0.5f, 1f })
        {
            var forward = Rarity.Load(new[] { en, de }.Ps(), value);
            var reversed = Rarity.Load(new[] { de, en }.Ps(), value);
            foreach (var word in new[] { "gift", "house", "haus", "the", "der", "zzyzx" })
                Assert.Equal(forward.Penalty(word, NoLanguages), reversed.Penalty(word, NoLanguages));
        }
        var everyday = Rarity.Load(new[] { en, de }.Ps(), 0f);
        Assert.True(everyday.Penalty("the", NoLanguages) < everyday.Penalty("gondola", NoLanguages));
        Assert.True(everyday.Penalty("der", NoLanguages) < everyday.Penalty("gondola", NoLanguages));
    }

    [Fact]
    public void Rarity_loads_packs_only_and_each_language_once()
    {
        var en = RealData.RarityPackPath("en");
        var rawList = Path.Combine(RealData.Sources, "wordlists", "en_50k.txt");
        RealData.Require(File.Exists(en) && File.Exists(rawList), "en rarity pack / en_50k.txt source missing");

        Assert.Throws<InvalidDataException>(() => Rarity.Load(rawList.P1()));          // a raw list is not a pack
        Assert.Throws<InvalidDataException>(() => Rarity.Load(new[] { en, en }.Ps())); // the same language twice
        Assert.Throws<FileNotFoundException>(() => Rarity.Load(Path.Combine(RealData.Processed, "rarity", "xx.txt").P1()));
        Assert.Throws<ArgumentException>(() => Rarity.Load(Array.Empty<string>().Ps()));
    }

    // ── Language: prefer words of certain languages ──

    // A fork whose two identical-vector midpoints differ only in language.
    private static Semantic LanguageForkSpace()
    {
        var mid = new[] { 0.7071f, 0.7071f };
        var v = new WordVectors();
        v.Add("start", "en", new[] { 1f, 0f });
        v.Add("middle", "en", (float[])mid.Clone());
        v.Add("medio", "es", (float[])mid.Clone());
        v.Add("goal", "en", new[] { 0f, 1f });
        return new Semantic(v, buildIndex: false);
    }

    [Theory]
    [InlineData(TravelMode.Walk, "es", "medio", "middle")]
    [InlineData(TravelMode.Walk, "en", "middle", "medio")]
    [InlineData(TravelMode.Gradient, "es", "medio", "middle")]
    [InlineData(TravelMode.Gradient, "en", "middle", "medio")]
    public void Language_picks_the_fork_in_the_preferred_language(TravelMode mode, string language, string chosen, string avoided)
    {
        var nav = new Navigator(
            new[] { new WeightedSpace(LanguageForkSpace(), 1f) },
            new[] { new WeightedAffinity(new Language(new[] { language }), 1f) },
            new NavigatorOptions(Mode: mode));

        var path = nav.Travel(Route.Between("start", "goal"));
        Assert.Contains(chosen, path);
        Assert.DoesNotContain(avoided, path);
    }

    [Fact]
    public void Language_reads_the_languages_the_navigator_knows()
    {
        var language = new Language(new[] { "ES", "es", " fr " }); // trimmed, case-insensitive, once each
        Assert.Equal(new[] { "ES", "fr" }.Length, language.Languages.Count);
        Assert.Equal(0f, language.Penalty("pain", new[] { "en", "fr" })); // one preferred reading is enough
        Assert.Equal(1f, language.Penalty("night", new[] { "en" }));
        Assert.Equal(1f, language.Penalty("zzyzx", NoLanguages));        // unknown to the mix

        var nav = new Navigator(LanguageForkSpace());
        Assert.Equal(new[] { "es" }, nav.LanguagesOf("medio"));
        Assert.Empty(nav.LanguagesOf("zzyzx"));
        Assert.Empty(new Navigator(new Orthographic(new[] { "medio" })).LanguagesOf("medio")); // no language-aware space
    }
}
