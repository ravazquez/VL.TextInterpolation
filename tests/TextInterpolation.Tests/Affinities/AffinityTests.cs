using VL.TextInterpolation.Affinities;
using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Affinities (docs/DESIGN.md §4): weighted preferences that re-rank candidates without proposing
/// any — each named after the quality it measures, with a Value saying where on it you want to
/// be. Verified in BOTH travel modes with a forked road: two words sit at the exact same spot in
/// meaning-space, so only the affinity can break the tie. The forks are built geometry; the
/// rankings come from the real rarity packs.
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
        new[] { new SpaceOptions(ForkSpace(), 1f, Mode: mode, Affinities: new[] { new WeightedAffinity(new Length(value), 1f) }) });

    [Theory]
    [MemberData(nameof(Modes.Both), MemberType = typeof(Modes))]
    public void A_short_length_breaks_the_tie_toward_the_shorter_word(TravelMode mode)
    {
        var path = WithLength(2, mode).Travel(Route.Between("start", "goal"));

        Assert.Contains("go", path);
        Assert.DoesNotContain("gooooooooo", path);
    }

    [Theory]
    [MemberData(nameof(Modes.Both), MemberType = typeof(Modes))]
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
            new[] { new SpaceOptions(ForkSpace(), 1f, Mode: new Walk(), Affinities: new[] { new WeightedAffinity(new Length(2), 0f) }) });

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

    // A fork where the two identical-vector midpoints are synonyms that differ only in how common
    // they are: everyday "get" and formal "obtain".
    private static Semantic RegisterForkSpace()
    {
        var mid = new[] { 0.7071f, 0.7071f };
        var v = new WordVectors();
        v.Add("start", "en", new[] { 1f, 0f });
        v.Add("get", "en", (float[])mid.Clone());
        v.Add("obtain", "en", (float[])mid.Clone());
        v.Add("goal", "en", new[] { 0f, 1f });
        return new Semantic(v, buildIndex: false);
    }

    private static Rarity EnglishRarity(float value)
    {
        RealData.Require(File.Exists(RealData.RarityPackPath("en")), "en rarity pack not built");
        return Rarity.Load(RealData.RarityPackPath("en").P1(), value);
    }

    [Theory]
    [MemberData(nameof(Modes.Both), MemberType = typeof(Modes))]
    public void Rarity_zero_picks_the_everyday_fork(TravelMode mode)
    {
        var nav = new Navigator(
            new[] { new SpaceOptions(RegisterForkSpace(), 1f, Mode: mode, Affinities: new[] { new WeightedAffinity(EnglishRarity(0f), 1f) }) });

        var path = nav.Travel(Route.Between("start", "goal"));
        Assert.Contains("get", path);
        Assert.DoesNotContain("obtain", path);
    }

    [Theory]
    [MemberData(nameof(Modes.Both), MemberType = typeof(Modes))]
    public void Rarity_one_picks_the_rare_fork(TravelMode mode)
    {
        var nav = new Navigator(
            new[] { new SpaceOptions(RegisterForkSpace(), 1f, Mode: mode, Affinities: new[] { new WeightedAffinity(EnglishRarity(1f), 1f) }) });

        var path = nav.Travel(Route.Between("start", "goal"));
        Assert.Contains("obtain", path);
        Assert.DoesNotContain("get", path);
    }

    [Fact]
    public void Rarity_is_rank_ordered_and_unknown_words_are_rarest()
    {
        var everyday = EnglishRarity(0f);
        Assert.True(everyday.Penalty("the", NoLanguages) < everyday.Penalty("cat", NoLanguages));
        Assert.True(everyday.Penalty("cat", NoLanguages) < everyday.Penalty("gondola", NoLanguages));
        Assert.Equal(1f, everyday.Penalty("zzyzx", NoLanguages)); // off the list = maximally rare

        var rare = EnglishRarity(1f);
        Assert.Equal(0f, rare.Penalty("zzyzx", NoLanguages));
        Assert.True(rare.Penalty("gondola", NoLanguages) < rare.Penalty("the", NoLanguages));
    }

    [Fact]
    public void A_middle_value_prefers_words_in_between()
    {
        // Rarity is the log of the rank, so the middle of the dial sits among words like "start",
        // far from both the most common ("the") and the rare ("arcane").
        var middle = EnglishRarity(0.5f);
        Assert.True(middle.Penalty("start", NoLanguages) < middle.Penalty("the", NoLanguages));
        Assert.True(middle.Penalty("start", NoLanguages) < middle.Penalty("arcane", NoLanguages));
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

    public static TheoryData<TravelMode, string, string, string> LanguageForks => new()
    {
        { new Walk(), "es", "medio", "middle" },
        { new Walk(), "en", "middle", "medio" },
        { new Gradient(), "es", "medio", "middle" },
        { new Gradient(), "en", "middle", "medio" },
    };

    [Theory]
    [MemberData(nameof(LanguageForks))]
    public void Language_picks_the_fork_in_the_preferred_language(TravelMode mode, string language, string chosen, string avoided)
    {
        var nav = new Navigator(
            new[] { new SpaceOptions(LanguageForkSpace(), 1f, Mode: mode, Affinities: new[] { new WeightedAffinity(new Language(new[] { language }), 1f) }) });

        var path = nav.Travel(Route.Between("start", "goal"));
        Assert.Contains(chosen, path);
        Assert.DoesNotContain(avoided, path);
    }

    [Fact]
    public void Language_steers_a_line_through_meaning_among_many_languages()
    {
        // With several languages loaded, the few words nearest the line at each place are seldom
        // in the preferred one, so a preference that only chose among them changed nothing. Now a
        // word it dislikes counts as further off the line, and the preferred language's words win.
        // Real data: the English, German and Spanish meaning packs.
        var meaning = RealData.LoadSemantic("en", "de", "es");
        var plain = new Navigator(meaning);
        var spanish = new Navigator(new[] { new SpaceOptions(meaning, Affinities: new[] { new WeightedAffinity(new Language(new[] { "es" }), 1f) }) });

        int plainSpanish = 0, preferringSpanish = 0, preferringBetween = 0;
        foreach (var (from, to) in new[] { ("king", "queen"), ("night", "day"), ("cat", "dog"), ("war", "peace") })
        {
            plainSpanish += plain.Travel(Route.Between(from, to)).Skip(1).SkipLast(1).Count(w => plain.LanguagesOf(w).Contains("es"));
            var between = spanish.Travel(Route.Between(from, to)).Skip(1).SkipLast(1).ToList();
            preferringBetween += between.Count;
            preferringSpanish += between.Count(w => spanish.LanguagesOf(w).Contains("es"));
        }

        Assert.True(preferringBetween > 0);
        Assert.True(preferringSpanish * 5 >= preferringBetween * 4, $"preferring Spanish: {preferringSpanish} of {preferringBetween} words between are Spanish");
        Assert.True(preferringSpanish > plainSpanish, $"Spanish words between: {plainSpanish} without the preference, {preferringSpanish} with it");
    }

    [Fact]
    public void Language_brings_words_of_its_languages_on_offer_in_a_walk()
    {
        // A walk chooses among the neighbors each space offers, and with four languages loaded few
        // of them are Spanish (about two in three of the words a Spanish preference took); a space
        // that knows languages now also offers its nearest words in the preferred one. Real data:
        // the English, German, French and Spanish sound packs.
        var sound = RealData.LoadPhonetic("en", "de", "fr", "es");
        var spanish = new Navigator(new[] { new SpaceOptions(sound, Affinities: new[] { new WeightedAffinity(new Language(new[] { "es" }), 1f) }) });

        int preferringSpanish = 0, preferringBetween = 0;
        foreach (var (from, to) in new[] { ("night", "day"), ("cat", "dog"), ("rain", "snow"), ("hand", "foot"), ("sun", "moon"), ("bread", "wine") })
        {
            var between = spanish.Travel(Route.Between(from, to)).Skip(1).SkipLast(1).ToList();
            preferringBetween += between.Count;
            preferringSpanish += between.Count(w => spanish.LanguagesOf(w).Contains("es"));
        }

        Assert.True(preferringBetween > 0);
        Assert.True(preferringSpanish * 5 >= preferringBetween * 4, $"preferring Spanish: {preferringSpanish} of {preferringBetween} words between are Spanish");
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
        Assert.Empty(new Navigator(RealData.Orthographic("en")).LanguagesOf("medio")); // no language-aware space
    }

    [Fact]
    public void A_preference_chooses_among_the_steps_and_never_cuts_a_walk_short()
    {
        // Charged in full, a preference for everyday words made each step dearer, and sound walks
        // leapt instead of stepping. Choosing among the steps on offer, they keep their steps and
        // take more everyday words. Real data: the English sound and rarity packs.
        var sound = RealData.LoadPhonetic("en");
        var everyday = EnglishRarity(0f);
        var plain = new Navigator(sound);
        var preferring = new Navigator(new[] { new SpaceOptions(sound, Affinities: new[] { new WeightedAffinity(everyday, 0.3f) }) });

        int plainBetween = 0, preferringBetween = 0;
        float plainRarity = 0f, preferringRarity = 0f;
        foreach (var (from, to) in new[] { ("cat", "dog"), ("light", "dark"), ("rain", "snow"), ("sun", "moon"), ("hand", "foot"), ("night", "day") })
        {
            var a = plain.Travel(Route.Between(from, to)).Skip(1).SkipLast(1).ToList();
            var b = preferring.Travel(Route.Between(from, to)).Skip(1).SkipLast(1).ToList();
            plainBetween += a.Count;
            preferringBetween += b.Count;
            plainRarity += a.Sum(w => everyday.Penalty(w, NoLanguages));
            preferringRarity += b.Sum(w => everyday.Penalty(w, NoLanguages));
        }

        Assert.True(preferringBetween * 3 >= plainBetween * 2,
            $"preferring everyday words cut the walks short: {preferringBetween} words between, {plainBetween} without");
        Assert.True(preferringRarity / Math.Max(1, preferringBetween) < plainRarity / Math.Max(1, plainBetween),
            $"preferring everyday words took rarer ones: {preferringRarity / preferringBetween:F2} vs {plainRarity / plainBetween:F2}");
    }
}
