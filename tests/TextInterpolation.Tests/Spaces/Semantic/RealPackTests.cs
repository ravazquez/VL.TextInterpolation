using VL.TextInterpolation.Navigation;
using VL.TextInterpolation.Spaces;
using Xunit;

namespace VL.TextInterpolation.Tests;

/// <summary>
/// Loading and quality of the real semantic packs. Loading: packs combine symmetrically whatever
/// their order, each language loads once, a selection narrows what was loaded, and a spelling
/// shared by two languages keeps both readings. Quality: a lemma-clean vocabulary, structurally
/// sound journeys, and bridges across all seven languages.
/// </summary>
public class RealPackTests
{
    private static string[] AllPacks => RealData.Languages.Select(RealData.SemanticPackPath).ToArray();

    // ── loading ──

    [Fact]
    public void Pack_order_never_changes_real_journeys()
    {
        var forward = RealData.LoadSemantic(RealData.Languages);
        var reversed = Semantic.Load(AllPacks.Reverse().ToArray().Ps());

        Assert.Equal(forward.Elements, reversed.Elements);
        foreach (var probe in new[] { "gift", "casa", "come", "night" })
            Assert.Equal(forward.Propose(probe, 8), reversed.Propose(probe, 8));

        foreach (var mode in new[] { TravelMode.Gradient, TravelMode.Walk })
        {
            var options = new NavigatorOptions(Mode: mode);
            foreach (var (from, to) in new[] { ("gift", "poison"), ("casa", "house"), ("night", "love") })
                Assert.Equal(
                    new Navigator(new[] { new SpaceOptions(forward, MinStep: 0.15f) }, null, options).Travel(Route.Between(from, to)),
                    new Navigator(new[] { new SpaceOptions(reversed, MinStep: 0.15f) }, null, options).Travel(Route.Between(from, to)));
        }
    }

    [Fact]
    public void Loading_the_same_language_twice_is_refused()
    {
        string en = RealData.SemanticPackPath("en"), de = RealData.SemanticPackPath("de");
        RealData.Require(File.Exists(en) && File.Exists(de), "en/de semantic packs not built");

        Assert.Throws<InvalidDataException>(() => Semantic.Load(new[] { en, de, en }.Ps()));
    }

    [Fact]
    public void A_languages_selection_narrows_what_was_loaded()
    {
        string en = RealData.SemanticPackPath("en"), es = RealData.SemanticPackPath("es"), de = RealData.SemanticPackPath("de");
        RealData.Require(new[] { en, es, de }.All(File.Exists), "en/es/de semantic packs not built");

        var spanish = Semantic.Load(new[] { en, es }.Ps(), languages: new[] { "es" });
        Assert.Equal(RealData.LoadSemantic("es").Elements.Count, spanish.Elements.Count);
        Assert.All(spanish.Elements, w => Assert.Equal("es", Assert.Single(spanish.LanguagesOf(w))));

        // German cannot leak into a Spanish and English selection: its words are not in the space…
        var spanishAndEnglish = Semantic.Load(new[] { en, es, de }.Ps(), languages: new[] { "es", "en" });
        Assert.All(spanishAndEnglish.Elements,
            w => Assert.All(spanishAndEnglish.LanguagesOf(w), l => Assert.True(l is "es" or "en", $"{w} is {l}")));

        // …and the selection keeps the same vectors: a selection, not a different vocabulary.
        Assert.Equal(RealData.LoadSemantic("en", "es").Distance("cat", "gato"), spanishAndEnglish.Distance("cat", "gato"));
    }

    [Fact]
    public void A_shared_spelling_engages_the_reading_that_fits_the_journey()
    {
        // "gift" is English (a present) and German (Gift = poison). Loading German brings the
        // spelling next to poison, while the English reading still sits by present.
        var english = RealData.LoadSemantic("en");
        var englishAndGerman = RealData.LoadSemantic("en", "de");

        Assert.True(englishAndGerman.Distance("gift", "poison") < english.Distance("gift", "poison"));
        Assert.Equal(english.Distance("gift", "present"), englishAndGerman.Distance("gift", "present"));

        // A journey from gift to poison runs along the German reading, through German words.
        var path = new Navigator(englishAndGerman, new NavigatorOptions(Mode: TravelMode.Gradient))
            .Travel(Route.Between("gift", "poison"));
        Assert.Contains(path.Skip(1).SkipLast(1), w => englishAndGerman.LanguagesOf(w).Contains("de"));
    }

    // ── quality ──

    [Fact]
    public void Close_pairs_journey_and_every_journey_approaches_monotonically()
    {
        var space = RealData.LoadSemantic("en");
        var nav = new Navigator(new[] { new SpaceOptions(space, MinStep: 0.15f, MaxSteps: 8) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));

        // Close pairs (king~queen is 0.08 apart) must still be journeys, not a single jump.
        foreach (var (a, b) in new[] { ("king", "queen"), ("cat", "dog"), ("day", "night") })
        {
            var path = nav.Travel(Route.Between(a, b));
            Assert.True(path.Count >= 4, $"{a}→{b} collapsed: {string.Join(" → ", path)}");
        }

        // Once a journey has left its start, it never steps away from its destination again.
        foreach (var (a, b) in new[] { ("king", "queen"), ("pencil", "ocean"), ("winter", "music"), ("love", "hate") })
        {
            var path = nav.Travel(Route.Between(a, b));
            for (int i = 2; i < path.Count; i++)
                Assert.True(space.Distance(path[i], b) < space.Distance(path[i - 1], b),
                    $"{a}→{b} steps away from the goal at {path[i - 1]} → {path[i]}: {string.Join(" → ", path)}");
        }
    }

    [Fact]
    public void English_pack_is_lemma_clean()
    {
        var words = new HashSet<string>(RealData.LoadSemantic("en").Elements);

        // Lemmas present…
        foreach (var w in new[] { "cat", "dog", "house", "run", "night" })
            Assert.Contains(w, words);

        // …their inflected forms filtered out by the data pipeline (no stemming in the engine),
        // including irregulars like "ran". (Forms that are ALSO words of their own rightly survive —
        // "running" the noun, "nights" the adverb, as in "I work nights": that's the homograph rule.)
        foreach (var w in new[] { "cats", "dogs", "houses", "ran", "walked" })
            Assert.DoesNotContain(w, words);

        // …and no ConceptNet compound nodes.
        Assert.DoesNotContain("pet_animal", words);
    }

    [Fact]
    public void English_gradient_journeys_are_structurally_sound()
    {
        var space = RealData.LoadSemantic("en");
        var nav = new Navigator(new[] { new SpaceOptions(space, MinStep: 0.15f) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));

        foreach (var (a, b) in new[] { ("cat", "dog"), ("day", "night"), ("water", "fire") })
        {
            var path = nav.Travel(Route.Between(a, b));

            Assert.Equal(a, path[0]);
            Assert.Equal(b, path[^1]);
            Assert.True(path.Count >= 5, $"{a}→{b} too thin: {string.Join(" → ", path)}");
            Assert.Equal(path.Count, path.Distinct(StringComparer.OrdinalIgnoreCase).Count());

            // Every waypoint is a usable word (letters only, no compounds/junk)…
            Assert.All(path, w => Assert.True(w.Length > 1 && w.All(char.IsLetter), $"junk word '{w}' in {a}→{b}"));

            // …and each step is a genuinely distinct concept (MinStep honoured).
            for (int i = 1; i < path.Count - 1; i++)
                Assert.True(space.Distance(path[i - 1], path[i]) >= 0.15f - 1e-3f,
                    $"near-duplicate step {path[i - 1]} → {path[i]} in {a}→{b}");
        }
    }

    [Fact]
    public void Journeys_bridge_across_languages()
    {
        var space = RealData.LoadSemantic(RealData.Languages);
        var nav = new Navigator(new[] { new SpaceOptions(space, MinStep: 0.15f, MaxSteps: 24) }, null, new NavigatorOptions(Mode: TravelMode.Gradient));

        // Journeys between different-language endpoints must produce real bridges…
        foreach (var (a, b) in new[] { ("hund", "gatto"), ("agua", "feuer"), ("собака", "cachorro") })
        {
            var path = nav.Travel(Route.Between(a, b));
            Assert.True(path.Count >= 5, $"{a}→{b} found no bridge: {string.Join(" → ", path)}");
        }

        // …and roam through several languages on the way.
        var journey = nav.Travel(Route.Between("love", "amour"));
        var languages = journey.SelectMany(space.LanguagesOf).Distinct().ToList();
        Assert.True(languages.Count >= 2,
            $"expected a multilingual bridge, got [{string.Join(",", languages)}]: {string.Join(" → ", journey)}");
    }

    [Fact]
    public void All_seven_languages_are_substantially_present_and_lemma_filtered()
    {
        var space = RealData.LoadSemantic(RealData.Languages);

        // Every language contributes a real share of the vocabulary (same pipeline as English).
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var word in space.Elements)
            foreach (var lang in space.LanguagesOf(word))
                counts[lang] = counts.GetValueOrDefault(lang) + 1;
        foreach (var lang in RealData.Languages)
            Assert.True(counts.GetValueOrDefault(lang) >= 10_000,
                $"{lang}: only {counts.GetValueOrDefault(lang)} words made it into the pack");

        var words = new HashSet<string>(space.Elements);

        // Everyday words from each language are present…
        foreach (var w in new[] { "dog", "perro", "hund", "chien", "cane", "собака", "cachorro" })
            Assert.Contains(w, words);

        // …and each language's lemma list filtered its plurals, same as English.
        foreach (var w in new[] { "dogs", "perros", "hunde", "chiens", "cani", "собаки", "cachorros" })
            Assert.DoesNotContain(w, words);
    }

    [Fact]
    public void Every_word_reports_its_languages()
    {
        var space = RealData.LoadSemantic(RealData.Languages);

        Assert.Contains("de", space.LanguagesOf("hund"));
        Assert.Contains("it", space.LanguagesOf("gatto"));
        Assert.Contains("en", space.LanguagesOf("dog"));
        Assert.Equal("ru", Assert.Single(space.LanguagesOf("собака"))); // Cyrillic cannot collide
    }
}
